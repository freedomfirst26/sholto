//! The vinyl-speed read: `Resampling/PolyphaseSincReader.cs` and `SincKernel.cs`.
mod kernel;
mod reader;

pub use kernel::{SincKernel, VarispeedParams};
pub use reader::{BLOCK_FRAMES, SincWork, sinc_read};
