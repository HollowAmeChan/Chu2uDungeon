---
name: chu2u-tripo-model-workflow
description: >-
  Runs Chu2uDungeon's standardized Tripo Studio MCP 3D asset production pipeline
  from Stage 0A clay-lowpoly LookDev and Stage 0B orthographic 4-view
  generation through Windows curl.exe upload grants, idempotent
  tripo_multiview_to_model submission, OBJ+JPG export to RawBaseline, and Unity
  +90 deg Y orientation handoff. Use when generating or replacing any 3D
  character, costume skin, fan mascot, monster, or statue prop via Tripo MCP.
---

# Chu2uDungeon Tripo 3D Model Production Workflow

Use this skill whenever producing a new or replacement 3D base mesh via the connected `tripo` MCP server in `Chu2uDungeon`.

## Authoritative References

- Full Tripo MCP SOP & troubleshooting: `Docs/Design/Tripo_3D_Model_Production_Workflow.md`
- Downstream humanoid Stage 2–5 pipeline: `Docs/Design/Tripo_Chibi_Articulated_Pipeline_Spec.md`
- Downstream mascot/monster Stage 2–3 pipeline: `Docs/Design/Tripo_Monster_Mascot_Pipeline_Spec.md`
- Upstream style anchor (ONLY allowed style master for Stage 0A/0B): `Docs/Design/CharacterArchive/KomatsuMidori_ClayLowPoly_StyleMaster.jpg`

## Decision Gate: Tripo vs Procedural Python

- Use **Tripo Smart Mesh P2** (`Nexus-v2.0-20260801`) for humanoid characters, complex costumes, and organic mascots/monsters.
- Consider **Tripo Smart Mesh P1** or **HD (`v3.1` / `v3.5`)** only for very simple round mascots/statues when conserving credits.
- Prefer **procedural Python low-poly generation** (`0` credits) for geometric props, signature weapons, or hollow floating accessories (e.g. `Yatuanzi` halo/wings, staves, lanterns).

## Required Pre-Flight Checks

1. Verify active queue first with `tripo_list_active_model_tasks` so you do not exceed plan concurrency slots.
2. Never print or cache signed upload grant URLs, headers, or credentials; never pass human-readable `result_key` labels into model task arguments.
3. If OAuth / API fails with unreachable IPv6 (`oauth.tripo3d.ai`), stop and ask the user to enable proxy TUN mode rather than substituting a low-quality mesh.
4. Keep credit estimates labeled as reference estimates (not live account charges), and remember own-model `tripo_export_model` consumes monthly export quota (review preview before exporting).

## 5-Step Execution Checklist

### Step 0A — Single Clay-LowPoly LookDev Image (User Gate)
- Anchor exclusively to `KomatsuMidori_ClayLowPoly_StyleMaster.jpg` (matte clay low-poly sculpt, warm soft studio AO, crisp facets, `#3A353A` studio background).
- Never feed raw 2D anime illustrations directly to Tripo, and never use Unity flat 4-band Toon screenshots (`*_FinalCanonical_4View.png`) as upstream style references.
- Keep natural cute 2-head proportions in Stage 0A (do NOT stretch top-down head height or neck length upstream; Stage 2 standardizes head/neck deterministically).
- Enforce thin wire-stick limbs + oversized round mitten hands & chunky boots/socks for humanoids (except explicitly approved oversized sleeves), and matte high-contrast silhouette blocks (no bright MatCap specular spots) for mascots.
- Wait for explicit user approval of Stage 0A before proceeding.

### Step 0B — Orthographic 4-View Generation & Baseline Crop
1. Upload approved Stage 0A image using `tripo_create_image_upload_grant` + Windows `curl.exe`:
   ```powershell
   curl.exe --disable --silent --show-error -X PUT "<upload_url>" `
     -H "Content-Type: <content_type>" `
     --data-binary "@<local_image_path>"
   ```
   Never use `--http2` on Windows, and never rely on PowerShell's `curl` alias.
2. Run `tripo_generate_multiview_images`, wait via `tripo_get_image_task`, and download via `tripo_get_image_asset`.
3. Inspect 4-view consistency (Front/Right/Back/Left feature parity, soft AO depth cues intact, round back-of-head, aligned feet, no degraded realistic hands/feet).
4. Crop into 4 uniform-baseline `1024x1024` white/solid-bg squares (`front.png`, `right.png`, `back.png`, `left.png`) with consistent bottom padding and verified Tripo left/right facing semantics (`left` faces image-left, `right` faces image-right).
5. Re-upload all 4 cropped views via `tripo_create_image_upload_grant` + `curl.exe` before calling `tripo_multiview_to_model`.

### Step 1 — Idempotent `tripo_multiview_to_model` Submission
- Standard humanoid preset: `family="smart_mesh"`, `model_version="Nexus-v2.0-20260801"`, `quad=true`, `face_limit=2500..3500`, `texture=true`, `delight=true`.
- Standard organic mascot preset: same P2 with `face_limit=1500..2200` (or P1/HD for budget simple forms).
- **Symmetry rule**: omit `symmetry` whenever the design has ANY asymmetric hairclip, bangs, armband, ribbon, tail pose, or outfit detail; pass `symmetry=true` only for strictly mirror-symmetric mascots.
- **Idempotency rule**: always pass a deterministic `idempotency_key` (e.g. `chu2u_<name>_mv_p2_v1`). On timeout or uncertain tool error, NEVER resubmit immediately — recover via `tripo_get_model_task_by_idempotency_key` and `tripo_list_active_model_tasks` first.

### Step 2 — Preview Verification & Export to `RawBaseline/`
1. Track completion via `tripo_get_model_task` / `tripo_get_model_task_progress`.
2. Inspect the generated preview first; only export once geometry passes visual sanity check (conserves monthly export quota).
3. Call `tripo_export_model` with `format="obj"`, `texture_packaging="zip"`, then fetch via `tripo_get_model_export`.
4. Save untouched archive outputs to:
   - `UnityProject/Assets/_Project/Art/Models/Characters/<Name>/RawBaseline/Mesh_<Name>_RawTripo.obj`
   - `UnityProject/Assets/_Project/Art/Models/Characters/<Name>/RawBaseline/Tex_<Name>_RawTripo.jpg`

### Step 3 — Orientation Contract & Downstream Handoff
- Tripo P2 OBJ exports face `+X` (right-handed) and import into Unity (left-handed) facing `-X`.
- **Never overwrite `RawBaseline/*.obj` vertex orientation** (breaks `Tools/process_*_chibi.py`).
- Place `RawTripo` display/statue visual children at `Quaternion.Euler(0f, +90f, 0f)` so they face Unity standard `+Z`.
- Hand off to `Tripo_Chibi_Articulated_Pipeline_Spec.md` (humanoids) or `Tripo_Monster_Mascot_Pipeline_Spec.md` (mascots), or wrap as a statue prop prefab with zeroed foot pivot + `+90° Y` visual child.
