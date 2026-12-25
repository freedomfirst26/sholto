//! `Characterisation/MathFResultTests.cs`, over the C# test's own table.

use std::path::Path;

use sholto_dsp::maths;

#[test]
#[cfg(target_os = "linux")]
fn every_row_of_the_mathf_table_still_holds() {
    let path = Path::new(env!("CARGO_MANIFEST_DIR"))
        .join("../../tests/Sholto.App.Audio.Tests/Characterisation/mathf-table.txt");
    let table = std::fs::read_to_string(&path).unwrap();
    let float = |hex: &str| f32::from_bits(u32::from_str_radix(hex, 16).unwrap());
    let mut rows = 0;
    let mut failures = Vec::new();
    for line in table.lines() {
        let field: Vec<&str> = line.split(' ').collect();
        let input: Vec<f32> = field[1].split(',').map(float).collect();
        let actual = match field[0] {
            "tanh" => maths::tanhf(input[0]),
            "tan" => maths::tanf(input[0]),
            "exp" => maths::expf(input[0]),
            "log" => maths::logf(input[0]),
            "pow" => maths::powf(input[0], input[1]),
            other => panic!("unknown function {other} in '{line}'"),
        };
        rows += 1;
        if actual.to_bits() != float(field[2]).to_bits() {
            failures.push(format!("{line} -> got {actual:e}"));
        }
    }
    assert!(rows > 50, "the table is missing rows");
    assert!(failures.is_empty(), "{}", failures.join("\n"));
}
