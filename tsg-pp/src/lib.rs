//! C functions around akatsuki-pp for the pp counter of TSG lazer.
//!
//! What is counted, and how, has to be the same as in `performance.py` and
//! `relax_speed.py` of bancho.

mod relax_speed;

use std::{panic::catch_unwind, slice};

use akatsuki_pp::{osu_2019::OsuPP, AnyPP, Beatmap, GameMode};

const RELAX: u32 = 1 << 7;

/// A map prepared for one play: its mods and speed do not change any more.
pub struct Play {
    map: Beatmap,
    mode: GameMode,
    mods: u32,
    clock_rate: Option<f64>,
    bonus: f64,
}

/// A play so far, counted like in stable.
#[repr(C)]
#[derive(Clone, Copy, Debug, Default)]
pub struct Hits {
    pub combo: u32,
    pub geki: u32,
    pub n300: u32,
    pub katu: u32,
    pub n100: u32,
    pub n50: u32,
    pub misses: u32,
    /// Objects played so far, 0 when it was the whole map.
    pub passed: u32,
}

impl Play {
    /// `clock_rate` only when the speed is not the usual one of the mods.
    pub fn new(osu: &[u8], mode: u8, mut mods: u32, clock_rate: Option<f64>) -> Option<Self> {
        let mode = match mode {
            0 => GameMode::Osu,
            1 => GameMode::Taiko,
            2 => GameMode::Catch,
            3 => GameMode::Mania,
            _ => return None,
        };

        // the library knows only DT
        if mods & (1 << 9) != 0 {
            mods |= 1 << 6;
        }

        if let (GameMode::Osu, true, Some(speed)) = (mode, mods & RELAX != 0, clock_rate) {
            if speed != relax_speed::mod_speed(mods) {
                let (map, mods, bonus) = relax_speed::relax_at_speed(osu, mods, speed)?;
                return Some(Self { map, mode, mods, clock_rate, bonus });
            }
        }

        let map = Beatmap::from_bytes(osu).ok()?;
        Some(Self { map, mode, mods, clock_rate, bonus: 1.0 })
    }

    pub fn pp(&self, hits: Hits) -> f64 {
        let n = |value: u32| value as usize;

        let pp = if self.mods & RELAX != 0 && self.mode == GameMode::Osu {
            let mut calc = OsuPP::new(&self.map)
                .mods(self.mods)
                .combo(n(hits.combo))
                .n300(n(hits.n300))
                .n100(n(hits.n100))
                .n50(n(hits.n50))
                .misses(n(hits.misses));
            if hits.passed > 0 {
                calc = calc.passed_objects(n(hits.passed));
            }
            calc.calculate().pp
        } else {
            let mut calc = AnyPP::new(&self.map)
                .mode(self.mode)
                .mods(self.mods)
                .n_geki(n(hits.geki))
                .n_katu(n(hits.katu))
                .n300(n(hits.n300))
                .n100(n(hits.n100))
                .n50(n(hits.n50))
                .n_misses(n(hits.misses))
                .combo(n(hits.combo));
            if hits.passed > 0 {
                calc = calc.passed_objects(n(hits.passed));
            }
            if let Some(rate) = self.clock_rate {
                calc = calc.clock_rate(rate);
            }
            calc.calculate().pp()
        };

        let pp = pp * self.bonus;
        if pp.is_finite() { pp } else { 0.0 }
    }
}

/// Null when the map cannot be read. `clock_rate` 0 means the usual speed of the mods.
///
/// # Safety
/// `osu` has to point to `length` bytes.
#[no_mangle]
pub unsafe extern "C" fn tsg_pp_open(
    osu: *const u8, length: usize, mode: u8, mods: u32, clock_rate: f64,
) -> *mut Play {
    if osu.is_null() {
        return std::ptr::null_mut();
    }
    let osu = slice::from_raw_parts(osu, length);
    let rate = (clock_rate > 0.0).then_some(clock_rate);
    match catch_unwind(|| Play::new(osu, mode, mods, rate)) {
        Ok(Some(play)) => Box::into_raw(Box::new(play)),
        _ => std::ptr::null_mut(),
    }
}

/// -1 when it could not be counted.
///
/// # Safety
/// `play` has to come from `tsg_pp_open` and not be closed yet.
#[no_mangle]
pub unsafe extern "C" fn tsg_pp_count(play: *const Play, hits: Hits) -> f64 {
    match play.as_ref() {
        Some(play) => catch_unwind(std::panic::AssertUnwindSafe(|| play.pp(hits))).unwrap_or(-1.0),
        None => -1.0,
    }
}

/// # Safety
/// `play` has to come from `tsg_pp_open` and not be used any more.
#[no_mangle]
pub unsafe extern "C" fn tsg_pp_close(play: *mut Play) {
    if !play.is_null() {
        drop(Box::from_raw(play));
    }
}
