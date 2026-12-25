# Third-party notices

Sholto itself is licensed under the [GNU GPL, version 3 or later](LICENSE) from v1.4.0 (v1.1.0 to v1.3.0 are under the PolyForm Shield License 1.0.0; v0.1.0 and v0.2.0 are under PolyForm Noncommercial 1.0.0 with a free grant for individuals; v0.3.0 and v1.0.0 are under the Business Source License 1.1).
It depends on the software below, each under its own license. Nothing here is
redistributed by Sholto unless the "Shipped" column says so — the external
tools, and the optional NVIDIA GPU pack, are fetched and installed separately by
the installer, `sholto-setup`, and invoked as processes.

## Beat detection: Beat This! (built in)

Sholto finds beats and downbeats with the **Beat This!** network (CPJKU, Johannes Kepler University Linz):
Francesco Foscarin, Jan Schlueter and Gerhard Widmer, "Beat This! Accurate beat tracking without DBN
postprocessing", Proceedings of the 25th International Society for Music Information Retrieval Conference
(ISMIR), 2024. Upstream: <https://github.com/CPJKU/beat_this>.

- **What Sholto ships.** The Beat This! "final0" model weights, converted unchanged (float32) to Sholto's own
  file format by `tools/beat-model/convert.py` and distributed as `beat-this-final0.sbm` (bundled in the release
  archives, and offered as the `models-v1` release asset). The upstream source of the weights is
  <https://cloud.cp.jku.at/public.php/dav/files/7ik4RrBKTS273gp/final0.ckpt>.
- **What Sholto wrote.** `src/Sholto.App.BeatTracking` is an independent C# implementation of the published
  architecture. No Beat This! source code is copied. It reproduces Beat This!'s results on our test tracks
  (beat F-measure 0.9999, identical tempo and bar phase on 17 of 17 tracks) and needs no Python or PyTorch.
- **Licence.** Beat This!'s README states: "The code and the published model weights are released under the
  MIT license. Note that some of the training files are fully copyrighted or under limited Creative Commons
  licenses, and it is up to the user to assess whether this may impact their use case." The training files are
  not used or shipped by Sholto. The MIT notice that applies to the weights, reproduced as required:

```
MIT License

Copyright (c) 2024 Institute of Computational Perception, JKU Linz, Austria

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

The same notice ships beside the weights as `LICENSE-beat-this.txt` and inside the `.sbm` header.

## Stem separation: Demucs (htdemucs), built in

Sholto splits a track into drums, bass, vocals and other with the **htdemucs** network from **Demucs** (Meta Platforms, Inc. and
affiliates), run through ONNX Runtime by Sholto's own worker, `sholto-stems`, and the beat tracker in Sholto. Upstream: <https://github.com/adefossez/demucs>.
Papers: Simon Rouard, Francisco Massa and Alexandre Défossez, "Hybrid Transformers for Music Source Separation", ICASSP 2023;
Alexandre Défossez, "Hybrid Spectrogram and Waveform Source Separation", Proceedings of the ISMIR 2021 Workshop on
Music Source Separation (the MDX workshop).

- **What Sholto ships.** The htdemucs *graph* (`tools/stem-model/htdemucs_core.onnx`, 888 KB), exported with `tools/stem-model/export.py` from
  the MIT-licensed Demucs code, with its spectrogram transform moved out of the graph. It contains no weight data: all 533 weight tensors are
  external. Beside it, `htdemucs_manifest.json` lists their names, shapes and offsets and the checksums of the files involved.
- **What Sholto does NOT ship: the weights.** The htdemucs weights are not covered by Demucs's MIT licence, and Sholto does not host, bundle or
  redistribute them. On the first stem separation, `sholto-stems` downloads Meta's original checkpoint (84 MB) from Meta's own server
  (`https://dl.fbaipublicfiles.com/demucs/hybrid_transformer/955717e8-8726e21a.th`) onto the user's machine, checks its SHA-256, converts it
  there to a float32 weights file (`<user data>/models/htdemucs/htdemucs_core.weights`) and deletes the download. This is what Demucs itself does
  on first use. The weights' licence, in the authors' words: the Demucs README ("License") says "Demucs code is released under the MIT license ...
  The license of the weights is not clear: MusDB contains some data that were only usable for research purpose. I sadly cannot help granting a
  license ... Do not write me to ask about it." and the maintainer wrote in facebookresearch/demucs issue #327 (2022-05-23): "The model weights are
  not covered by the MIT license, and are provided only for scientific purposes." Whether the weights may be used in a commercial product is
  therefore an open question that this design neither resolves nor worsens: it is the position of every Demucs user today.
- **What Sholto wrote.** `src/Sholto.StemWorker` is an independent C# implementation of Demucs 4.1.0's inference around that graph: the
  spectrogram transform and its inverse, the segmenting (one shift, split, overlap 0.25), the weighted overlap-add and the 16-bit output. No Demucs
  source code is copied into the worker. On three library tracks its stems match Demucs's, run with the same shift, at 47 to 63 dB SDR. The idea of
  keeping the transform outside the graph is shared with sevagh/demucs.onnx (MIT, Copyright (c) 2023 Sevag H), which solved the same problem in
  C++; nothing was copied from it.
- **Licence of the code.** The Demucs code is MIT, reproduced here as required (also in `tools/stem-model/LICENSE-demucs.txt`):

```
MIT License

Copyright (c) Meta Platforms, Inc. and affiliates.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## External tools (installed separately, invoked as processes)

| Tool | Role | Required? | License |
|---|---|---|---|
| ffmpeg | audio decoding (`FfmpegDecodeStrategy`): the only M4A/AAC decoder and the first choice for MP3 (NLayer is the MP3 backup if ffmpeg is missing or fails) | yes, for M4A/AAC; recommended for MP3 | LGPL-2.1+, or GPL-2.0+ for `--enable-gpl` builds (most distro builds). Invoked as a separate process; not linked, not shipped. |

## Bundled libraries (NuGet, redistributed with Sholto)

| Package | Role | License |
|---|---|---|
| Avalonia (+ Desktop, Skia, Themes.Fluent, Fonts.Inter) | UI toolkit | MIT |
| SoundFlow | audio engine (miniaudio) | MIT |
| NAudio | WAV / MP3 decoding | MIT |
| NLayer.NAudioSupport | MP3 decoding | MIT |
| z440.atl.core | audio tag reading | MIT |
| Microsoft.Extensions.Options | configuration | MIT |
| Microsoft.Data.Sqlite | storage | MIT |
| Microsoft.EntityFrameworkCore.Sqlite | storage | MIT |
| Microsoft.ML.OnnxRuntime (+ the GPU build) | runs the htdemucs graph in `sholto-stems` | MIT |

All of the above are MIT and are compatible with GPL-3.0-or-later and with Sholto's commercial licence. The optional GPU pack's NVIDIA CUDA and cuDNN libraries are
under NVIDIA's own licences; Sholto never ships them, the installer fetches them from NVIDIA's feed onto the user's machine.

Debug builds from source also reference AvaloniaUI.DiagnosticsSupport (AvaloniaUI OÜ; no licence stated in the package). It is not part of release builds or the release archives.

## The MCP bridge, `sholto-mcp` (redistributed with Sholto)

`sholto-mcp` (`src/Sholto.McpBridge`) lets an AI assistant drive a running Sholto. It is in the release archives as a program of its own;
the Sholto program does not use the packages below. The licences are the ones each package states.

| Package | Role | License |
|---|---|---|
| ModelContextProtocol.Core 2.5.0 (the Model Context Protocol C# SDK, <https://github.com/modelcontextprotocol/csharp-sdk>; © Model Context Protocol a Series of LF Projects, LLC.) | speaks MCP to the assistant | Apache-2.0 |
| Microsoft.Extensions.AI.Abstractions 11.1.0 (© Microsoft Corporation) | needed by the SDK | MIT |
| Microsoft.Extensions.DependencyInjection.Abstractions 11.0.1 (© Microsoft Corporation) | needed by the SDK | MIT |
| Microsoft.Extensions.Logging.Abstractions 11.0.1 (© Microsoft Corporation) | needed by the SDK | MIT |
| System.Diagnostics.DiagnosticSource 11.0.1 (© Microsoft Corporation) | needed by the SDK | MIT |
| Microsoft.NETCore.App.Runtime.linux-x64 (the .NET 10 runtime, built into the program) | runs it | MIT |

The SDK is used unchanged, and its package has no NOTICE file. The Apache License 2.0 that applies to it, reproduced as required:

```
                                 Apache License
                           Version 2.0, January 2004
                        http://www.apache.org/licenses/

   TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION

   1. Definitions.

      "License" shall mean the terms and conditions for use, reproduction,
      and distribution as defined by Sections 1 through 9 of this document.

      "Licensor" shall mean the copyright owner or entity authorized by
      the copyright owner that is granting the License.

      "Legal Entity" shall mean the union of the acting entity and all
      other entities that control, are controlled by, or are under common
      control with that entity. For the purposes of this definition,
      "control" means (i) the power, direct or indirect, to cause the
      direction or management of such entity, whether by contract or
      otherwise, or (ii) ownership of fifty percent (50%) or more of the
      outstanding shares, or (iii) beneficial ownership of such entity.

      "You" (or "Your") shall mean an individual or Legal Entity
      exercising permissions granted by this License.

      "Source" form shall mean the preferred form for making modifications,
      including but not limited to software source code, documentation
      source, and configuration files.

      "Object" form shall mean any form resulting from mechanical
      transformation or translation of a Source form, including but
      not limited to compiled object code, generated documentation,
      and conversions to other media types.

      "Work" shall mean the work of authorship, whether in Source or
      Object form, made available under the License, as indicated by a
      copyright notice that is included in or attached to the work
      (an example is provided in the Appendix below).

      "Derivative Works" shall mean any work, whether in Source or Object
      form, that is based on (or derived from) the Work and for which the
      editorial revisions, annotations, elaborations, or other modifications
      represent, as a whole, an original work of authorship. For the purposes
      of this License, Derivative Works shall not include works that remain
      separable from, or merely link (or bind by name) to the interfaces of,
      the Work and Derivative Works thereof.

      "Contribution" shall mean any work of authorship, including
      the original version of the Work and any modifications or additions
      to that Work or Derivative Works thereof, that is intentionally
      submitted to Licensor for inclusion in the Work by the copyright owner
      or by an individual or Legal Entity authorized to submit on behalf of
      the copyright owner. For the purposes of this definition, "submitted"
      means any form of electronic, verbal, or written communication sent
      to the Licensor or its representatives, including but not limited to
      communication on electronic mailing lists, source code control systems,
      and issue tracking systems that are managed by, or on behalf of, the
      Licensor for the purpose of discussing and improving the Work, but
      excluding communication that is conspicuously marked or otherwise
      designated in writing by the copyright owner as "Not a Contribution."

      "Contributor" shall mean Licensor and any individual or Legal Entity
      on behalf of whom a Contribution has been received by Licensor and
      subsequently incorporated within the Work.

   2. Grant of Copyright License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      copyright license to reproduce, prepare Derivative Works of,
      publicly display, publicly perform, sublicense, and distribute the
      Work and such Derivative Works in Source or Object form.

   3. Grant of Patent License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      (except as stated in this section) patent license to make, have made,
      use, offer to sell, sell, import, and otherwise transfer the Work,
      where such license applies only to those patent claims licensable
      by such Contributor that are necessarily infringed by their
      Contribution(s) alone or by combination of their Contribution(s)
      with the Work to which such Contribution(s) was submitted. If You
      institute patent litigation against any entity (including a
      cross-claim or counterclaim in a lawsuit) alleging that the Work
      or a Contribution incorporated within the Work constitutes direct
      or contributory patent infringement, then any patent licenses
      granted to You under this License for that Work shall terminate
      as of the date such litigation is filed.

   4. Redistribution. You may reproduce and distribute copies of the
      Work or Derivative Works thereof in any medium, with or without
      modifications, and in Source or Object form, provided that You
      meet the following conditions:

      (a) You must give any other recipients of the Work or
          Derivative Works a copy of this License; and

      (b) You must cause any modified files to carry prominent notices
          stating that You changed the files; and

      (c) You must retain, in the Source form of any Derivative Works
          that You distribute, all copyright, patent, trademark, and
          attribution notices from the Source form of the Work,
          excluding those notices that do not pertain to any part of
          the Derivative Works; and

      (d) If the Work includes a "NOTICE" text file as part of its
          distribution, then any Derivative Works that You distribute must
          include a readable copy of the attribution notices contained
          within such NOTICE file, excluding those notices that do not
          pertain to any part of the Derivative Works, in at least one
          of the following places: within a NOTICE text file distributed
          as part of the Derivative Works; within the Source form or
          documentation, if provided along with the Derivative Works; or,
          within a display generated by the Derivative Works, if and
          wherever such third-party notices normally appear. The contents
          of the NOTICE file are for informational purposes only and
          do not modify the License. You may add Your own attribution
          notices within Derivative Works that You distribute, alongside
          or as an addendum to the NOTICE text from the Work, provided
          that such additional attribution notices cannot be construed
          as modifying the License.

      You may add Your own copyright statement to Your modifications and
      may provide additional or different license terms and conditions
      for use, reproduction, or distribution of Your modifications, or
      for any such Derivative Works as a whole, provided Your use,
      reproduction, and distribution of the Work otherwise complies with
      the conditions stated in this License.

   5. Submission of Contributions. Unless You explicitly state otherwise,
      any Contribution intentionally submitted for inclusion in the Work
      by You to the Licensor shall be under the terms and conditions of
      this License, without any additional terms or conditions.
      Notwithstanding the above, nothing herein shall supersede or modify
      the terms of any separate license agreement you may have executed
      with Licensor regarding such Contributions.

   6. Trademarks. This License does not grant permission to use the trade
      names, trademarks, service marks, or product names of the Licensor,
      except as required for reasonable and customary use in describing the
      origin of the Work and reproducing the content of the NOTICE file.

   7. Disclaimer of Warranty. Unless required by applicable law or
      agreed to in writing, Licensor provides the Work (and each
      Contributor provides its Contributions) on an "AS IS" BASIS,
      WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or
      implied, including, without limitation, any warranties or conditions
      of TITLE, NON-INFRINGEMENT, MERCHANTABILITY, or FITNESS FOR A
      PARTICULAR PURPOSE. You are solely responsible for determining the
      appropriateness of using or redistributing the Work and assume any
      risks associated with Your exercise of permissions under this License.

   8. Limitation of Liability. In no event and under no legal theory,
      whether in tort (including negligence), contract, or otherwise,
      unless required by applicable law (such as deliberate and grossly
      negligent acts) or agreed to in writing, shall any Contributor be
      liable to You for damages, including any direct, indirect, special,
      incidental, or consequential damages of any character arising as a
      result of this License or out of the use or inability to use the
      Work (including but not limited to damages for loss of goodwill,
      work stoppage, computer failure or malfunction, or any and all
      other commercial damages or losses), even if such Contributor
      has been advised of the possibility of such damages.

   9. Accepting Warranty or Additional Liability. While redistributing
      the Work or Derivative Works thereof, You may choose to offer,
      and charge a fee for, acceptance of support, warranty, indemnity,
      or other liability obligations and/or rights consistent with this
      License. However, in accepting such obligations, You may act only
      on Your own behalf and on Your sole responsibility, not on behalf
      of any other Contributor, and only if You agree to indemnify,
      defend, and hold each Contributor harmless for any liability
      incurred by, or claims asserted against, such Contributor by reason
      of your accepting any such warranty or additional liability.

   END OF TERMS AND CONDITIONS

   APPENDIX: How to apply the Apache License to your work.

      To apply the Apache License to your work, attach the following
      boilerplate notice, with the fields enclosed by brackets "[]"
      replaced with your own identifying information. (Don't include
      the brackets!)  The text should be enclosed in the appropriate
      comment syntax for the file format. We also recommend that a
      file or class name and description of purpose be included on the
      same "printed page" as the copyright notice for easier
      identification within third-party archives.

   Copyright [yyyy] [name of copyright owner]

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
```

## The Rust sound engine, `libsholto_engine.so` (experimental, redistributed with Sholto)

The release archives carry a second sound engine, written in Rust (`native/`). It is experimental and off by default: it is chosen
with `SHOLTO_AUDIO_ENGINE=native`. It is one library file beside the Sholto program, and this is what is compiled into it. The
licence texts and copyright lines of the Rust crates are generated by `cargo about` when a release is built, and added to the end of
the copy of this file that is in the archive.

| Software | Role | License |
|---|---|---|
| libm 0.2.16 (<https://github.com/rust-lang/libm>) | maths functions | MIT |
| rtrb 0.4.1 (<https://github.com/mgeier/rtrb>) | queue between the app and the sound thread | MIT OR Apache-2.0 |
| wide 1.8.0 (<https://github.com/Lokathor/wide>), with bytemuck 1.25.2 | four numbers at a time in the tempo change | Zlib OR Apache-2.0 OR MIT |
| The Rust standard library (<https://github.com/rust-lang/rust>) | built into every Rust library | MIT OR Apache-2.0; used under the Apache License 2.0, reproduced above |
| miniaudio 0.11.24 (<https://github.com/mackron/miniaudio>, unmodified, in `native/vendor/miniaudio`) | opens the sound card | Unlicense OR MIT-0; used under the Unlicense, below |

miniaudio's licence, as it chooses:

```
This is free and unencumbered software released into the public domain.

Anyone is free to copy, modify, publish, use, compile, sell, or distribute this
software, either in source code form or as a compiled binary, for any purpose,
commercial or non-commercial, and by any means.

In jurisdictions that recognize copyright laws, the author or authors of this
software dedicate any and all copyright interest in the software to the public
domain. We make this dedication for the benefit of the public at large and to
the detriment of our heirs and successors. We intend this dedication to be an
overt act of relinquishment in perpetuity of all present and future rights to
this software under copyright law.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN
ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

For more information, please refer to <http://unlicense.org/>
```

## Keeping this file honest

Any PR that adds a dependency must add it here with its license — see
[CONTRIBUTING.md](https://github.com/freedomfirst26/sholto/blob/main/CONTRIBUTING.md).
