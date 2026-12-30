# 3D-Printed Mount: Thermalright Trofeo Vision 11.3" on MOZA R9

A rigid, zero-support 3D-printable bracket that mounts a **Thermalright Trofeo Vision 11.3"** (`271.84 × 70.38 × 14 mm`) directly onto a **MOZA R9** Direct Drive wheelbase using the base's two original top **M3** screen mounting holes (`90 mm` pitch).

| Assembled on MOZA R9 | Exploded Assembly |
|---|---|
| ![Assembled on MOZA R9](images/mount-assembled.png) | ![Exploded Assembly](images/mount-exploded.png) |

| Snap-In Lateral Clips & USB-C Cutout | Single-Plate Print Layout (Zero Supports) |
|---|---|
| ![Snap-In Clips](images/mount-clips.png) | ![Print Orientation](images/mount-print.png) |

---

## Download

- **[`moza-r9-trofeo-vision-mount.3mf`](moza-r9-trofeo-vision-mount.3mf)** — Single-plate 3MF containing all 3 parts pre-oriented for zero-support printing (Main C-rail triangle bracket + Left & Right snap-in side stops). Compatible with OrcaSlicer, Bambu Studio, PrusaSlicer, and Cura.

---

## Engineering & Dimensions

- **Base compatibility**: **MOZA R9** (`2 × M3` top holes, `90 mm` spacing, `16 mm` setback from front face — *verify setback on your base revision with calipers*).
- **Screen compatibility**: **Thermalright Trofeo Vision 11.3"** (`271.84 × 70.38 × 14 mm`, visible LCD `252.46 × 57.55 mm`).
- **Rigidity under FFB**: Single closed-triangle profile (foot + backrest + rear strut, `4 mm` walls, internal fillets) with `10°` backward tilt and `4 mm` C-rail lips that only cover the black bezel.
- **Tool-free retention**: Slide the screen in from the side, then push the two L-shaped end-stops into the rear dovetail slots until they click. Both stops include a **`16 mm` USB-C pass-through notch** and release by lifting the rear flex tab.
- **Thermal airflow**: 45°-diamond cutouts on the foot, backrest, and rear strut allow heat to escape from the MOZA R9 top heatsink fins while printing cleanly without supports.
- **Hardware required (BOM)**: Only **`2 × M3 × 8 mm`** socket-head screws (countersunk into the foot, with straight screwdriver access bores through the rear strut).

---

## Recommended 3D Print Settings

- **Orientation**: Pre-oriented in the `.3mf` — main bracket printed **lying on its side** so all FFB bending loads stay in the layer plane (**no supports needed**).
- **Material**: PLA or PETG *(if using PLA, avoid direct sun/car heat above ~55 °C; PETG recommended for warm rooms)*.
- **Walls / Infill**: `4` walls (`classic` wall generator) + `20%` infill (~`148 g` total).
- **Layer height**: `0.28 mm` (or `0.20 mm` for smoother clip tolerances).
- **Bed adhesion**: `6 mm` outer brim recommended (the bracket stands ~124 mm tall on its side).
- **Assembly note**: Tighten the two M3 screws gently without stripping the base threads.
