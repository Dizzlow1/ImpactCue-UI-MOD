#[repr(C)]
#[derive(Copy, Clone, Default, Debug, PartialEq)]
pub struct Totals {
    loose: i32,
    reserve: i32,
    grenades: i32,
    magazines: i32,
    compass: i32,
}

#[repr(C)]
#[derive(Copy, Clone)]
pub struct Supply {
    flags: u32,
    count: i32,
}

const LOOSE: u32 = 1;
const MAG: u32 = 2;
const COMPATIBLE: u32 = 4;
const MOUNTED: u32 = 8;
const GRENADE: u32 = 16;
const COMPASS: u32 = 32;
const SAME_CALIBER: u32 = 64;

fn count_supplies(items: &[Supply]) -> Totals {
    let mut result = Totals::default();
    for &Supply { flags, count } in items {
        if flags & MOUNTED != 0 {
            continue;
        }
        let n = count.max(0);
        if flags & COMPASS != 0 {
            result.compass = 1;
        } else if flags & GRENADE != 0 {
            result.grenades = result.grenades.saturating_add(n);
        } else if flags & MAG != 0 {
            if flags & COMPATIBLE != 0 {
                result.magazines += 1;
            }
            if flags & SAME_CALIBER != 0 {
                result.reserve = result.reserve.saturating_add(n);
            }
        } else if flags & (LOOSE | SAME_CALIBER) == LOOSE | SAME_CALIBER {
            result.loose = result.loose.saturating_add(n);
            result.reserve = result.reserve.saturating_add(n);
        }
    }
    result
}

/// # Safety
/// SAFETY: The caller pins len initialized Supply records for the duration of this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn impact_supplies(data: *const Supply, len: i32) -> Totals {
    if data.is_null() || !(1..=1_000_000).contains(&len) {
        return Totals::default();
    }
    // SAFETY: The checked length comes from the same pinned span as data.
    count_supplies(unsafe { std::slice::from_raw_parts(data, len as usize) })
}

#[unsafe(no_mangle)]
pub extern "C" fn impact_bearing(right: f32, forward: f32) -> f32 {
    if !right.is_finite() || !forward.is_finite() || right * right + forward * forward < 0.0001 {
        return f32::NAN;
    }
    right.atan2(forward).to_degrees()
}

#[unsafe(no_mangle)]
pub extern "C" fn impact_hand(current: f32, capacity: f32, normalized: f32) -> f32 {
    if current.is_finite() && capacity.is_finite() && capacity > 0.0 {
        (current / capacity).clamp(0.0, 1.0)
    } else if normalized.is_finite() {
        normalized.clamp(0.0, 1.0)
    } else {
        0.0
    }
}

const CYRILLIC: [&str; 32] = [
    "a", "b", "v", "g", "d", "e", "zh", "z", "i", "y", "k", "l", "m", "n", "o", "p", "r", "s", "t",
    "u", "f", "kh", "ts", "ch", "sh", "shch", "", "y", "", "e", "yu", "ya",
];

fn romanize(input: &[u16], out: &mut [u16]) -> usize {
    let mut written = 0;
    for &v in input {
        let chars = match v {
            0x410..=0x44f => CYRILLIC[((v - 0x410) % 32) as usize],
            0x401 | 0x451 => "yo",
            _ => {
                if written == out.len() {
                    return 0;
                }
                out[written] = v;
                written += 1;
                continue;
            }
        };
        for (i, byte) in chars.bytes().enumerate() {
            if written == out.len() {
                return 0;
            }
            out[written] = if i == 0 && v < 0x430 {
                byte.to_ascii_uppercase()
            } else {
                byte
            } as u16;
            written += 1;
        }
    }
    written
}

/// # Safety
/// SAFETY: Input and output must be distinct pinned UTF-16 buffers of len and cap units.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn impact_latin(input: *const u16, len: i32, out: *mut u16, cap: i32) -> i32 {
    if input.is_null() || out.is_null() || !(1..=1024).contains(&len) || !(1..=4096).contains(&cap)
    {
        return 0;
    }
    // SAFETY: The caller supplies separate live buffers and the lengths are bounded above.
    unsafe {
        romanize(
            std::slice::from_raw_parts(input, len as usize),
            std::slice::from_raw_parts_mut(out, cap as usize),
        ) as i32
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    fn item(flags: u32, count: i32) -> Supply {
        Supply { flags, count }
    }
    #[test]
    fn full_kit() {
        let a = count_supplies(&[
            item(MAG | MOUNTED | SAME_CALIBER, 30),
            item(LOOSE | MOUNTED | SAME_CALIBER, 1),
            item(MAG | COMPATIBLE | SAME_CALIBER, 25),
            item(LOOSE | MOUNTED | SAME_CALIBER, 25),
            item(LOOSE | SAME_CALIBER, 60),
            item(LOOSE | SAME_CALIBER, 15),
            item(MAG | COMPATIBLE, 0),
            item(LOOSE, 50),
            item(MAG, 8),
            item(GRENADE, 2),
            item(COMPASS, 1),
        ]);
        assert_eq!(
            a,
            Totals {
                loose: 75,
                reserve: 100,
                magazines: 2,
                grenades: 2,
                compass: 1
            }
        );
    }
    #[test]
    fn empty_and_negative() {
        assert_eq!(
            count_supplies(&[item(LOOSE | SAME_CALIBER, -1)]),
            Totals::default()
        );
        assert_eq!(
            // SAFETY: An empty input is rejected before constructing a slice.
            unsafe { impact_supplies(std::ptr::null(), 0) },
            Totals::default()
        );
    }
    #[test]
    fn cross_loaded_magazine() {
        let a = count_supplies(&[item(MAG | SAME_CALIBER, 11), item(MAG | COMPATIBLE, 22)]);
        assert_eq!((a.reserve, a.loose, a.magazines), (11, 0, 1));
    }
    #[test]
    fn safe_addition() {
        assert_eq!(
            count_supplies(&[item(LOOSE | SAME_CALIBER, i32::MAX); 2]).reserve,
            i32::MAX
        );
    }
    #[test]
    fn direction() {
        assert_eq!(impact_bearing(1., 0.), 90.);
        assert_eq!(impact_bearing(0., 1.), 0.);
        assert_eq!(impact_bearing(0., -1.).abs(), 180.);
        assert_eq!(impact_bearing(-1., 0.), -90.);
        assert!(impact_bearing(0., 0.).is_nan());
    }
    #[test]
    fn hands() {
        assert_eq!(impact_hand(1., 4., 0.8), 0.25);
        assert_eq!(impact_hand(0., 0., 0.6), 0.6);
        assert_eq!(impact_hand(f32::NAN, 0., f32::NAN), 0.);
    }
    #[test]
    fn names() {
        let input: Vec<u16> = "Ёж Щука Яша Иван 123 日本".encode_utf16().collect();
        let mut out = [0; 128];
        let len = romanize(&input, &mut out);
        assert_eq!(
            String::from_utf16(&out[..len]).unwrap(),
            "Yozh Shchuka Yasha Ivan 123 日本"
        );
        assert_eq!(romanize(&input, &mut out[..3]), 0);
    }
}
