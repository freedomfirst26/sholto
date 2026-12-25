//! One deck: its source, play state and effect chain. It stands where `SoundFlowDeckPlayback`, SoundFlow's
//! `SoundPlayer` and `HandoverFeed` stand in the C#.
//!
//! What each state renders, as SoundFlow's player does it: a deck that is playing is read until the buffer is full; a
//! paused, ended or empty deck is not read at all (a seek or handover waits) and gives silence. In every state the
//! silence or sound goes through the effect chain, so tails ring on.

use sholto_dsp::SetupError;
use sholto_dsp::fx::trans::TransClock;
use sholto_dsp::resample::{SincKernel, SincWork, VarispeedParams};
use sholto_dsp::source::{Audio, DeckSource, LoopBounds, STEM_COUNT, SourceParams};
use sholto_dsp::stretch::{KeyLockParams, KeyLockStretcher};

use crate::abi::{BorrowedSamples, sh_engine_config};
use crate::chain::{Chain, Mem, memory};
use crate::events::EventSender;
use crate::state::DeckSnapshot;

pub type Stems = [BorrowedSamples; STEM_COUNT];
pub type Kernel = SincKernel<Mem>;
type Source = DeckSource<KeyLockStretcher<Mem>, Mem, Mem>;

/// The providers' tunables, from the config.
pub fn source_params(config: &sh_engine_config) -> SourceParams {
    let o = &config.options;
    SourceParams {
        varispeed: VarispeedParams {
            max_speed: o.varispeed_max_speed,
            sinc_taps: o.varispeed_sinc_taps,
            sinc_phases: o.varispeed_sinc_phases,
            sinc_cutoff: o.varispeed_sinc_cutoff,
            sinc_kaiser_beta: o.varispeed_sinc_kaiser_beta,
        },
        key_lock: KeyLockParams {
            window_frames: o.key_lock_window_frames as usize,
            search_frames: o.key_lock_search_frames as usize,
            correlation_decimation: o.key_lock_correlation_decimation as usize,
            min_speed: o.key_lock_min_speed,
            max_speed: o.key_lock_max_speed,
        },
        loop_fade_ms: o.loop_fade_ms,
    }
}

pub struct Deck {
    number: u32,
    source: Source,
    chain: Chain,
    /// This buffer's post-effect stereo, before the fader.
    stereo: Mem,
    /// Lent while the deck plays the whole track; given back as soon as stems are asked for.
    track: Option<BorrowedSamples>,
    stems: Option<Stems>,
    playing: bool,
    /// The length of the track the playhead is still counted against until the stems take over.
    before_handover: Option<u64>,
    length: u64,
    /// The speed last asked for, for the beat-gate.
    tempo_speed: f32,
    pub master_gain: f32,
    pub cue: bool,
    /// The last order applied for this deck.
    pub applied_seq: u64,
}

impl Deck {
    /// Allocates all of the deck's memory; `block_frames` is the longest buffer it will be asked for.
    pub fn new(
        number: u32,
        config: &sh_engine_config,
        block_frames: usize,
    ) -> Result<Self, SetupError> {
        let params = source_params(config);
        let stretcher = KeyLockStretcher::new(
            &params.key_lock,
            memory(KeyLockStretcher::<Mem>::memory_len(&params.key_lock)),
        )?;
        let work = SincWork::new(
            &params.varispeed,
            memory(SincWork::<Mem>::window_len(&params.varispeed)),
        )?;
        let tails = memory(Source::loop_tails_len(&params));
        Ok(Self {
            number,
            source: DeckSource::new(&params, stretcher, work, tails)?,
            chain: Chain::new(config)?,
            stereo: memory(block_frames * 2),
            track: None,
            stems: None,
            playing: false,
            before_handover: None,
            length: 0,
            tempo_speed: 1.0,
            master_gain: 1.0,
            cue: false,
            applied_seq: 0,
        })
    }

    pub fn chain(&mut self) -> &mut Chain {
        &mut self.chain
    }

    fn loaded(&self) -> bool {
        self.track.is_some() || self.stems.is_some()
    }

    fn release_audio(&mut self, events: &mut EventSender) {
        if let Some(track) = self.track.take() {
            events.release(self.number, track);
        }
        if let Some(stems) = self.stems.take() {
            for stem in stems {
                events.release(self.number, stem);
            }
        }
    }

    /// What a new provider starts with, on a paused player.
    fn start_over(&mut self, length: u64) {
        self.source.load(length);
        self.source.set_speed(1.0);
        self.source.set_key_lock(false);
        self.playing = false;
        self.before_handover = None;
        self.length = length;
    }

    pub fn load(&mut self, track: BorrowedSamples, events: &mut EventSender) {
        self.release_audio(events);
        self.start_over(track.as_slice().len() as u64);
        self.track = Some(track);
    }

    pub fn unload(&mut self, events: &mut EventSender) {
        self.release_audio(events);
        self.start_over(0);
    }

    /// `SwitchToStems`: speed and Key lock stay as they are (the host sends what the new provider is to have). With
    /// `now`, or while the deck is not playing, the handover happens here (`HandOverTo(next, now: true)`, made by a
    /// read into an empty buffer, amendment 28). On an empty deck the stems start at 0, on a paused player.
    pub fn switch_to_stems(
        &mut self,
        stems: Stems,
        now: bool,
        kernel: &Kernel,
        events: &mut EventSender,
    ) {
        let length = stems
            .iter()
            .map(|stem| stem.as_slice().len())
            .min()
            .unwrap_or(0) as u64;
        if self.loaded() {
            self.before_handover.get_or_insert(self.length);
        } else {
            self.playing = false;
        }
        // The next read is of the stems, so the track and any earlier stems are never read again.
        self.release_audio(events);
        self.source.switch_to_stems(length);
        self.length = length;
        if now || !self.playing {
            self.source
                .read(kernel, Audio::Stems(borrow_stems(&stems)), &mut []);
            self.before_handover = None;
        }
        self.stems = Some(stems);
    }

    pub fn play(&mut self, playing: bool) {
        self.playing = playing && self.loaded();
    }

    /// SoundFlow's player holds a seek to the last frame (amendment 41) and lands on a frame boundary, before the
    /// provider sees it.
    pub fn seek(&mut self, sample: u64) {
        let length = self.before_handover.unwrap_or(self.length);
        if self.loaded() && length >= 2 {
            self.source.seek(sample.min(length - 2) & !1);
        }
    }

    pub fn set_speed(&mut self, speed: f32) {
        self.source.set_speed(speed);
    }

    /// What the beat gate follows. It stays across loads, as the C# playback's does.
    pub fn set_tempo_speed(&mut self, speed: f32) {
        if !speed.is_nan() {
            self.tempo_speed = speed;
        }
    }

    pub fn set_key_lock(&mut self, on: bool) {
        self.source.set_key_lock(on);
    }

    /// Only a stem deck loops; the wrap tail is captured first.
    pub fn set_loop(&mut self, bounds: Option<LoopBounds>) {
        let Some(stems) = &self.stems else {
            return;
        };
        if let Some(bounds) = bounds {
            self.source.build_loop_tail(borrow_stems(stems), bounds.end);
        }
        self.source.set_loop(bounds);
    }

    pub fn set_stem_gain(&mut self, stem: u32, gain: f32) {
        self.source.set_stem_gain(stem as usize, gain);
    }

    /// One buffer of the deck: the source, then the chain. Returns the post-effect stereo, `frames` long (or as long
    /// as the deck's memory allows).
    pub fn render(&mut self, frames: usize, kernel: &Kernel, events: &mut EventSender) -> &[f32] {
        let samples = (frames * 2).min(self.stereo.len());
        let Some(out) = self.stereo.get_mut(..samples) else {
            return &[];
        };
        out.fill(0.0);
        if self.playing && !out.is_empty() {
            let audio = match (&self.stems, &self.track) {
                (Some(stems), _) => Some(Audio::Stems(borrow_stems(stems))),
                (None, Some(track)) => Some(Audio::Track(track.as_slice())),
                (None, None) => None,
            };
            if let Some(audio) = audio {
                self.before_handover = None;
                let ended = fill(&mut self.source, kernel, audio, out);
                if ended {
                    self.playing = false;
                    events.end_of_track(self.number);
                }
            }
        }
        let position = if self.track.is_some() || self.stems.is_some() {
            self.source.position()
        } else {
            0
        };
        let clock = TransClock {
            position_frames: (position / 2) as i64,
            speed: self.tempo_speed,
        };
        self.chain.process(out, clock);
        out
    }

    pub fn snapshot(&self) -> DeckSnapshot {
        let loaded = match (&self.stems, &self.track) {
            (Some(_), _) => 2,
            (None, Some(_)) => 1,
            (None, None) => 0,
        };
        DeckSnapshot {
            position: if loaded == 0 {
                0.0
            } else {
                self.source.position_exact()
            },
            playing: self.playing,
            loaded,
            length_samples: self.before_handover.unwrap_or(self.length),
            stretched: self.source.stretched(),
        }
    }
}

fn borrow_stems(stems: &Stems) -> [&[f32]; STEM_COUNT] {
    let [drums, vocals, bass, other] = stems;
    [
        drums.as_slice(),
        vocals.as_slice(),
        bass.as_slice(),
        other.as_slice(),
    ]
}

/// SoundFlow's direct path: ask for what is left until the buffer is full. A read of nothing is the end of the track;
/// the player then reads once more, keeps what that gives (held to full scale) and stops.
fn fill(source: &mut Source, kernel: &Kernel, audio: Audio<'_>, out: &mut [f32]) -> bool {
    let frames = out.len() / 2;
    let mut filled = 0;
    while filled < frames {
        let Some(rest) = out.get_mut(filled * 2..) else {
            break;
        };
        let read = source.read(kernel, audio, rest);
        if read == 0 {
            let more = source.read(kernel, audio, rest);
            for sample in rest.iter_mut().take(more * 2) {
                *sample = sample.clamp(-1.0, 1.0);
            }
            return true;
        }
        filled += read;
    }
    false
}
