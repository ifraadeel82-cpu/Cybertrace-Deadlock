# LEVEL DOCUMENTATION

| Scene | Rooms | Chapters | Status |
|---|---|---|---|
| TestScene (Scenes/Shared) | Test room: jump boxes, ramp, narrow corridor, desk | – | Built by menu tool |
| MainMenu | Menu | – | Not started |
| Headquarters | Plaza, reception, security checkpoint, executive corridor + 2 meeting rooms, CEO office, IT department, research office | 1, 2, 4 | Chapters 1-2 built by tool |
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

## Headquarters, Chapter 2 wing (west of the corridor)
| Area | Size (m) | Key contents |
|---|---|---|
| IT department | 10.5 x 12 | Locked door (opens after Chapter 1), server racks, network operations wall, 5 workstations, **Ethan**, **Ethan's workstation (Caesar cipher → E06, login records)** |
| Research office | 7.5 x 8 | Locked door (opens after the login puzzle), project board, server cabinet, **research terminal** (hidden folders, connections, mail, deleted DEADLOCK configs + hacker message) |

**Flow:** IT door → Ethan refuses → show E01 → cipher (E06) → login records → research office → hacker message → Ethan's confession → security alert → save (chapter 3).
