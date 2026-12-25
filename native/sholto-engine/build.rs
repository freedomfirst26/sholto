//! Two jobs, each in its own place: the sound card's C code (src/device/build.rs) and the generated C# declarations.

include!("src/device/build.rs");

fn main() {
    println!("cargo::rerun-if-changed=build.rs");
    build_device();
    generate_bindings();
}

/// Writes the C# declarations of src/abi.rs into `OUT_DIR` and, except in CI, over the committed copy. In CI the
/// committed copy is left alone, so that the test `abi_generated_file` can tell it is out of date.
fn generate_bindings() {
    const COMMITTED: &str = "../../src/Sholto.App.Audio.Native/NativeMethods.g.cs";
    println!("cargo::rerun-if-changed=src/abi.rs");
    println!("cargo::rerun-if-changed={COMMITTED}");
    println!("cargo::rerun-if-env-changed=CI");
    let out_dir = std::env::var("OUT_DIR").expect("cargo sets OUT_DIR");
    let generated = std::path::Path::new(&out_dir).join("NativeMethods.g.cs");
    csbindgen::Builder::default()
        .input_extern_file("src/abi.rs")
        .csharp_dll_name("sholto_engine")
        .csharp_namespace("Sholto.App.Audio.Native")
        .csharp_class_name("NativeMethods")
        .csharp_class_accessibility("internal")
        .csharp_generate_const_filter(|name| name.starts_with("SH_"))
        .csharp_file_footer(error_codes())
        .generate_csharp_file(&generated)
        .expect("csbindgen reads src/abi.rs");
    if std::env::var_os("CI").is_some() {
        return;
    }
    let fresh = std::fs::read(&generated).expect("just written");
    // Only the repository has a place for it; a packaged crate does not.
    if std::path::Path::new("../../src").is_dir()
        && std::fs::read(COMMITTED).ok() != Some(fresh.clone())
    {
        std::fs::create_dir_all("../../src/Sholto.App.Audio.Native").expect("create the C# folder");
        std::fs::write(COMMITTED, fresh).expect("write the C# declarations");
    }
}

/// csbindgen leaves out constants with a minus sign, so the error codes are read from src/abi.rs and appended.
fn error_codes() -> String {
    let source = std::fs::read_to_string("src/abi.rs").expect("src/abi.rs is there");
    let constants: String = source
        .lines()
        .filter_map(|line| line.strip_prefix("pub const SH_ERR_"))
        .filter_map(|rest| rest.strip_suffix(';')?.split_once(": i32 = "))
        .map(|(name, value)| format!("        internal const int SH_ERR_{name} = {value};\n"))
        .collect();
    format!(
        "\nnamespace Sholto.App.Audio.Native\n{{\n    internal static unsafe partial class NativeMethods\n    {{\n{constants}    }}\n}}\n"
    )
}
