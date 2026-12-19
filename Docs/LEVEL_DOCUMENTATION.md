# LEVEL DOCUMENTATION

| Scene | Rooms | Chapters | Status |
|---|---|---|---|
| TestScene (Scenes/Shared) | Test room: jump boxes, ramp, narrow corridor, desk | – | Built by menu tool |
| MainMenu | Menu | – | Not started |
| Headquarters | Plaza, reception, security checkpoint, executive corridor + 2 meeting rooms, CEO office (Ch1 part) | 1, 2, 4 | Chapter 1 area built by tool |
| ServerRoom | Server room | 3 | Not started |
| AILab | AI lab + ending | 5 | Not started |

## Headquarters, Chapter 1 area (built by CYBERTRACE > Build Headquarters)
| Area | Size (m) | Key contents |
|---|---|---|
| Plaza | 24 x 16 | Player start (0, 0, -6) facing the entrance |
| Reception | 14 x 12, 6 high | Glass facade, NEXUS logo wall, reception counter, receptionist, sofas, arrival camera |
| Security checkpoint | 8 x 6 | Guard desk, guard, **security terminal (E03)**, CCTV screens, turnstiles |
| Executive corridor | 3 x 20 | Navy carpet, teal floor strips, glass meeting rooms, DEADLOCK screens |
| CEO office | 10 x 8 | Window wall, desk, **computer (E04 + USB)**, **drawer (E01)**, **note (E02)**, **broken glass (E05)**, Adrian's body, crime tape, evidence markers |

**Surfaces (Step 2):** marble (reception, checkpoint), navy carpet (corridor, meeting rooms), wood planks (CEO office), concrete pavers (plaza), white plaster walls/ceilings, navy plaster accent walls. Sky: Canary Wharf HDRI.
**Audio:** office ambience loop (2D), notification beep, UI clicks.
**Lighting:** sun (mixed) + baked point lights, reflection probe per room, light probes for characters, global post-processing (`PP_Headquarters`).
**Completion:** E01–E05 collected and the USB email read, then the ending plays.
