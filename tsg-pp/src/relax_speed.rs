//! pp of osu!relax at a speed of its own, the same trick as in `relax_speed.py` of bancho.
//!
//! The formula for relax always takes 1.5x for DT and 0.75x for HT, so the times
//! of the map are stretched instead. Together with the speed of the mod it gives
//! the speed of the play.

use akatsuki_pp::Beatmap;

const EASY: u32 = 1 << 1;
const HARD_ROCK: u32 = 1 << 4;
const DOUBLE_TIME: u32 = (1 << 6) | (1 << 9);
const HALF_TIME: u32 = 1 << 8;

// lowest, middle and highest AR/OD in ms (0, 5 and 10)
const AR_MS: (f64, f64, f64) = (1800.0, 1200.0, 450.0);
const OD_MS: (f64, f64, f64) = (80.0, 50.0, 20.0);

pub fn mod_speed(mods: u32) -> f64 {
    if mods & DOUBLE_TIME != 0 {
        1.5
    } else if mods & HALF_TIME != 0 {
        0.75
    } else {
        1.0
    }
}

/// AR or OD whose time in ms is `stretch` times longer than the one of `value`.
fn stretched(value: f64, (low, mid, high): (f64, f64, f64), stretch: f64) -> f64 {
    let time = stretch
        * if value > 5.0 {
            mid + (high - mid) * (value - 5.0) / 5.0
        } else {
            mid - (mid - low) * (5.0 - value) / 5.0
        };
    if time < mid {
        5.0 + (mid - time) / (mid - high) * 5.0
    } else {
        5.0 - (time - mid) / (low - mid) * 5.0
    }
}

struct Settings {
    ar: Option<f64>,
    od: f64,
    cs: f64,
    hp: f64,
}

/// The .osu file with other times, and its difficulty settings.
fn stretched_map(osu: &[u8], stretch: f64) -> (String, Settings) {
    let text = String::from_utf8_lossy(osu);
    let mut settings = Settings { ar: None, od: 5.0, cs: 5.0, hp: 5.0 };
    let mut out = String::with_capacity(text.len() + text.len() / 2);
    let mut section = "";

    for line in text.trim_start_matches('\u{feff}').split('\n').map(|l| l.trim_end_matches('\r')) {
        if line.starts_with('[') {
            section = line.trim();
        } else if section == "[Difficulty]" {
            if let Some((key, value)) = line.split_once(':') {
                if let Ok(value) = value.trim().parse::<f64>() {
                    match key.trim() {
                        "ApproachRate" => settings.ar = Some(value),
                        "OverallDifficulty" => settings.od = value,
                        "CircleSize" => settings.cs = value,
                        "HPDrainRate" => settings.hp = value,
                        _ => {}
                    }
                }
            }
        } else if line.contains(',') && (section == "[TimingPoints]" || section == "[HitObjects]") {
            let mut parts: Vec<String> = line.split(',').map(str::to_owned).collect();
            stretch_line(&mut parts, section == "[TimingPoints]", stretch);
            out.push_str(&parts.join(","));
            out.push('\n');
            continue;
        }
        out.push_str(line);
        out.push('\n');
    }
    (out, settings)
}

/// Stops at the first thing that is not a number, like the version in Python.
fn stretch_line(parts: &mut [String], timing: bool, stretch: f64) -> Option<()> {
    fn times(part: &mut String, stretch: f64) -> Option<()> {
        *part = (part.trim().parse::<f64>().ok()? * stretch).to_string();
        Some(())
    }
    if timing {
        times(parts.get_mut(0)?, stretch)?;
        // negative: slider velocity, not a time
        if parts.get(1)?.trim().parse::<f64>().ok()? > 0.0 {
            times(parts.get_mut(1)?, stretch)?;
        }
    } else {
        times(parts.get_mut(2)?, stretch)?;
        // spinner: when it ends
        if parts.get(3)?.trim().parse::<i64>().ok()? & 8 != 0 {
            times(parts.get_mut(5)?, stretch)?;
        }
    }
    Some(())
}

/// The map to give to the library, its mods, and a multiplier for pp.
pub fn relax_at_speed(osu: &[u8], mut mods: u32, speed: f64) -> Option<(Beatmap, u32, f64)> {
    let stretch = mod_speed(mods) / speed;
    let (content, base) = stretched_map(osu, stretch);
    let mut map = Beatmap::from_bytes(content.as_bytes()).ok()?;

    let (mut ar, mut od, mut cs, mut hp) = (base.ar.unwrap_or(base.od), base.od, base.cs, base.hp);
    let mut bonus = 1.0;

    if mods & HARD_ROCK != 0 {
        // the library keeps AR and OD at 10 or less with HR, so HR is counted here
        ar = (ar * 1.4).min(10.0);
        od = (od * 1.4).min(10.0);
        hp = (hp * 1.4).min(10.0);
        cs = (cs * 1.3).min(10.0);
        mods &= !HARD_ROCK;
        if mods & DOUBLE_TIME != 0 {
            bonus = 1.025;
        }
    }

    let halved = if mods & EASY != 0 { 2.0 } else { 1.0 }; // the library halves them itself with EZ
    map.ar = (stretched(ar / halved, AR_MS, stretch) * halved) as f32;
    map.od = (stretched(od / halved, OD_MS, stretch) * halved) as f32;
    map.cs = cs as f32;
    map.hp = hp as f32;
    Some((map, mods, bonus))
}
