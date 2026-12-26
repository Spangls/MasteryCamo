# Mastery Progression (`progression.json`)

Starting in **`v1.2.0`**, **MasteryCamo** defaults to a CoD-inspired **Sequential Per-Class Mastery Progression** system configurable in:

```text
BepInEx/config/MasteryCamo/progression.json
```

The file is created automatically on first launch. Click **Reload** in the in-game **MASTERY CAMO** window to apply changes without restarting the game.

---

## How Sequential Mode Works

Progress is tracked across **8 core weapon classes** (plus **Grenade Launchers** as an optional 9th bonus class that counts toward Damascus):

- Assault Rifles (`assaultRifle`)
- Assault Carbines (`assaultCarbine`)
- SMGs (`smg`)
- Shotguns (`shotgun`)
- Marksman Rifles (`marksmanRifle`)
- Bolt-Action Rifles (`sniperRifle`)
- Machine Guns (`machinegun`)
- Pistols (`pistol`)
- *Optional Bonus:* Grenade Launchers (`grenadeLauncher`)

Non-combat or custom modded classes (e.g. `specialWeapon`) unlock **Gold** / **Platinum** automatically once you have unlocked that tier on at least one tracked class.

### Strict Sequential Order (Default: Variant B)

When `"SequentialCounting": true`, each tier only starts counting **after** its prerequisite is unlocked:

1. **Gold** *(per weapon class)*: `60` kills + `20` headshots
2. **Platinum** *(per weapon class, starts after Gold on that class)*: `100` kills + `30` PMCs + `3` bosses
3. **Damascus** *(any weapon, starts after `6` classes have Platinum)*: `150` headshots
4. **Dark Matter** *(any weapon, starts after Damascus)*: `150` PMCs + `20` bosses

> **Skipping Classes:** You only need **6** Platinum classes (out of 8 core + optional Grenade Launchers) to start Damascus, so you can skip 2-3 classes you dislike.

### In-Raid Notifications & Native Achievements

- Unlocking a tier during a raid displays a native in-game notification toast (controllable via `ShowInRaidUnlockNotifications`).
- The first time you unlock each tier (`Gold`, `Platinum`, `Damascus`, `Dark Matter`), the server automatically grants the corresponding native Mastery achievement on your profile.
- **Quest Unlocks** (`Harmonic Breach` and `Solar Nova` via endgame in-game quests) and **Event Camos** (`Cat-Girl Smile`) are unaffected by `progression.json`.

### Existing / Old Profiles

The base game stores total kills per weapon class (`KilledWithAssaultRifle`, etc.), but does **not** track headshots, PMC kills, or boss kills per weapon class, nor kill order across tiers. In `Sequential` mode, counters start accumulating cleanly from installation in your server profile file (`SPT_Runtime/user/MasteryCamo/<profileId>.json`).

- Set `"KeepLegacyAchievementUnlocks": true` if you want camos whose native achievement is already unlocked on an old profile to stay usable.
- Set `"Mode": "Global"` to revert to the `v1.0`/`v1.1` global achievement-based unlock system.

---

## Configuration Reference

| Field | Default | Description |
| :--- | :--- | :--- |
| `Mode` | `"Sequential"` | `"Sequential"` (per-class system below) or `"Global"` (v1.0/v1.1 achievement/quest mode). |
| `SequentialCounting` | `true` | `true`: next tier starts counting only after its prerequisite unlocks. `false`: counters run in parallel. |
| `ClassesRequiredForDamascus` | `6` | Number of Platinum weapon classes required before Damascus unlocks (`1-9`). |
| `IncludeGrenadeLaunchersAsBonus` | `true` | Lets `grenadeLauncher` count as one of the required Platinum classes. |
| `KeepLegacyAchievementUnlocks` | `false` | Keeps a Mastery camo usable if your profile already earned its native achievement. |
| `ShowInRaidUnlockNotifications` | `true` | Shows an in-raid notification toast when a tier unlocks. |
| `Gold` / `Platinum` / `Damascus` / `DarkMatter` | *See below* | Threshold objects with `Kills`, `Headshots`, `PmcKills`, and `BossKills` (`0` = ignored). |

---

## Ready-to-Use Presets

### 1. Default - Long Wipe (Variant B)
`~1,780` total kills, `~330` PMCs, `38` bosses.

```json
{
  "SchemaVersion": 1,
  "Mode": "Sequential",
  "SequentialCounting": true,
  "ClassesRequiredForDamascus": 6,
  "IncludeGrenadeLaunchersAsBonus": true,
  "KeepLegacyAchievementUnlocks": false,
  "ShowInRaidUnlockNotifications": true,
  "Gold": { "Kills": 60, "Headshots": 20, "PmcKills": 0, "BossKills": 0 },
  "Platinum": { "Kills": 100, "Headshots": 0, "PmcKills": 30, "BossKills": 3 },
  "Damascus": { "Kills": 0, "Headshots": 150, "PmcKills": 0, "BossKills": 0 },
  "DarkMatter": { "Kills": 0, "Headshots": 0, "PmcKills": 150, "BossKills": 20 }
}
```

### 2. Balanced (Faster)
`~1,330` total kills, `~220` PMCs, `27` bosses.

```json
{
  "SchemaVersion": 1,
  "Mode": "Sequential",
  "SequentialCounting": true,
  "ClassesRequiredForDamascus": 6,
  "IncludeGrenadeLaunchersAsBonus": true,
  "KeepLegacyAchievementUnlocks": false,
  "ShowInRaidUnlockNotifications": true,
  "Gold": { "Kills": 50, "Headshots": 15, "PmcKills": 0, "BossKills": 0 },
  "Platinum": { "Kills": 80, "Headshots": 0, "PmcKills": 20, "BossKills": 2 },
  "Damascus": { "Kills": 0, "Headshots": 100, "PmcKills": 0, "BossKills": 0 },
  "DarkMatter": { "Kills": 0, "Headshots": 0, "PmcKills": 100, "BossKills": 15 }
}
```

### 3. Hardcore (All 8 Classes)
`~2,600+` total kills, `~480+` PMCs, `70` bosses.

```json
{
  "SchemaVersion": 1,
  "Mode": "Sequential",
  "SequentialCounting": true,
  "ClassesRequiredForDamascus": 8,
  "IncludeGrenadeLaunchersAsBonus": true,
  "KeepLegacyAchievementUnlocks": false,
  "ShowInRaidUnlockNotifications": true,
  "Gold": { "Kills": 80, "Headshots": 25, "PmcKills": 0, "BossKills": 0 },
  "Platinum": { "Kills": 120, "Headshots": 0, "PmcKills": 40, "BossKills": 5 },
  "Damascus": { "Kills": 0, "Headshots": 200, "PmcKills": 0, "BossKills": 0 },
  "DarkMatter": { "Kills": 0, "Headshots": 0, "PmcKills": 240, "BossKills": 30 }
}
```

### 4. Legacy Global (v1.0 / v1.1 Behavior)
Reverts to global profile-wide achievement requirements (no per-class tracking).

```json
{
  "SchemaVersion": 1,
  "Mode": "Global"
}
```

---

## Custom / Addon Presets

Any custom camo JSON can bind itself to a progression tier using `"ProgressionTier"` inside `"UnlockRequirement"` (`"Gold"`, `"Platinum"`, `"Damascus"`, or `"DarkMatter"`):

```json
"UnlockRequirement": {
  "ProgressionTier": "Platinum",
  "AchievementId": "6a7b8c9d0000000000000002",
  "Hint": "Unlock Platinum on this weapon class"
}
```
