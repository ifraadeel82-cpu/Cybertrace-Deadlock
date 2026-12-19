# LEVEL DOCUMENTATION

| Scene | Rooms | Chapters | Status |
|---|---|---|---|
| TestScene (Scenes/Shared) | Test room: jump boxes, ramp, narrow corridor, desk | – | Built by menu tool |
| MainMenu | Menu | – | Not started |
| Headquarters | Plaza, reception, security checkpoint, executive corridor + 2 meeting rooms, CEO office, IT department, research office | 1, 2, 4 | Chapters 1, 2, 4 built by tool |
| ServerRoom | Vestibule, server hall, maintenance room, emergency exit | 3 | Built by tool |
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

## ServerRoom (Chapter 3, built by CYBERTRACE > Build Server Room)
| Area | Size (m) | Key contents |
|---|---|---|
| Vestibule | 4 x 6 | Player start, security door (closes in the lockdown) |
| Server hall | 18 x 18, 3.6 high | Rack walls, two island rows, open fight area, **network monitor (E07)**, **access terminal** (records, devices, deleted logs), **main console** (recover file → ambush), red alarm beacons |
| Maintenance room | 3 x 4 | Where the attacker waits behind a locked door |
| Emergency exit | 3 x 5 | Opens after the fight; walking in ends the chapter |

**Lighting:** hall lights Mixed (they flicker), rack glow baked, red spot beacons realtime. **Flow:** investigate → recover file → lockdown → fight (third person) → E08 + recording → exit → save (chapter 4).

## Headquarters, Chapter 4 (executive floor, east of the corridor)
Built by **CYBERTRACE > Add Chapter 4 To Open Headquarters** (or the full Build Headquarters).
| Area | Where (metres) | Contents |
|---|---|---|
| Conference room (meeting room 1) | x[1.5,7] z[20,28], glass door z 25.6-27.0 | Victoria Hayes; opens after E09 |
| Executive boardroom (meeting room 2) | x[1.5,7] z[28,36], glass door z 29.2-30.6 | Marcus Reed; opens after Olivia's interview |
| Executive archive | x[7,11.5] z[28,36], metal door in the boardroom's east wall z 34.2-35.6 | Record shelves, records terminal (E10); opens with the contractor card after Marcus |
| IT department (Chapter 2 room) | Olivia at (-7.4, 24.9) | Olivia Park |
| Research office (Chapter 2 room) | research computer | New entry: deleted project files (E09) |
Chapter 4 start point: corridor (0, 19.6), facing north.
## AILab (Chapter 5, built by CYBERTRACE > Build AI Lab (Chapter 5))
| Area | Where (metres) | Contents |
|---|---|---|
| Entry corridor | x[-1.5,1.5] z[-5,0] | Lab door (locked after Marcus enters); Marcus waits at (0, -3.6) |
| AI laboratory | x[-9,9] z[0,18], 4.2 m high | AI core (centre), central terminal + 3 monitors (E12 puzzle, purge abort), north wall screen |
| Server archive (west) | racks along x -8 | Server archive console at (-7.4, 9.25): E11 |
| Adrian's corner (east) | cabinet + investigation archive at (7.4, 4.6) | E13 (cabinet), E14 (archive console) |
| Purge console / locker | (-4.5, 16.2) / (5.5, 16.5) | Marcus starts the purge / goes for the locker in the final scene |
Chapter 5 start point: (0, 1.4), facing north. Light: one Mixed main light + emissive glows, ambient 0.35, alarm beacons.

## Headquarters, Epilogue (chapter 6)
Added by Build AI Lab (or Build Headquarters). Start (0, 4) facing south, 3 police lights outside the entrance,
EpilogueCamera at (3.4, 1.7, -13.5). Plays only after Chapter 5 is complete (`ch5_complete`).
