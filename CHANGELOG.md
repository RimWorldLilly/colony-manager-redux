# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- Mod-wide Production reserved-stock defaults now use the Lilly Framework mod / hierarchical-category / item picker instead of a long FloatMenu. The same picker supports both global defaults and per-job ingredient overrides.

- This fork now targets RimWorld 1.7 only. Removed 1.5/1.6 entries from About metadata and load folders, and made non-1.7 MSBuild requests fail explicitly.

### Build

- CI publishes an install-ready RimWorld 1.7 ZIP and commits the built DLLs into `1.7/Assemblies` and each optional integration's `Integrations/<name>/1.7/Assemblies` folder. After the publish job completes, the normal GitHub source ZIP also contains those compiled DLLs.

### Changed

- Changed the package ID to `Lilly.ColonyManagerRedux` for the Lilly mod namespace.

### Fixed

- Job Defaults now prune target definitions removed with disabled mods, including animal, plant, mineral and building entries. Livestock also removes obsolete animal overrides and training targets, and resets a stale selected override before drawing the settings panel.

### Dependencies

- ilyvion's Laboratory: v0.35.0

### Added

- New manager jobs can inherit target filters from Job Defaults, including inverted filters and an option to allow every target. Hunting keeps separate filters for meat and leather; mining configures minerals and buildings under the tab's shared filter mode.
- Threshold-based manager tabs now have a direct 'No threshold' checkbox, and the Hunting, Forestry, Foraging and Mining Job Defaults can enable it for newly created jobs.

## [0.29.0] - 2026-12-23

### Dependencies

- ilyvion's Laboratory: v0.32.0

> [!IMPORTANT]  
> This release requires an update to ilyvion's Laboratory!

### Added

- Jobs with a threshold can be set to 'No threshold', which keeps them active no matter how much you have in stock, until you suspend them. Choose it from the comparison menu in the threshold details on the Hunting, Forestry, Foraging and Mining tabs and for Production jobs that consume surplus, or with the 'No threshold' toggle for Production jobs that maintain stock.
- For mod authors: jobs using Trigger_Threshold's AllOps or AccumulationOnlyOps now also offer 'No threshold'. See the wiki's ManagerJob page.
- Colony Manager now explains itself through the game's learning helper. New lessons cover what the mod does, setting up a job, getting it managed, thresholds, job priorities and each of the manager tabs. They show up when they become relevant and highlight the parts of the screen they talk about. You can also read them at any time from the learning helper's full list, and turning off the learning helper turns them off too.
- For mod authors: a manager tab can have a learning helper lesson of its own, set with ManagerDef's managerTabConceptDef. See the wiki's Learning-helper-lessons page.
- Hunting jobs can mark their animals for [Kill For Me](https://steamcommunity.com/sharedfiles/filedetails/?id=1629854111)'s animal packs instead of for your hunters, with the new 'Use Kill For Me' setting shown when that mod is active. Each job has its own setting, so one job can have dangerous animals hunted while another sends your packs after the harmless ones. The default for new jobs is on the Hunting page of the 'Job Defaults' settings tab. Implements [#7](https://github.com/ilyvion/colony-manager-redux/issues/7).
- Managers no longer keep working on a job that never finishes. After 12 in-game hours of work on one job, not counting breaks, they stop and go on to the next one, and the stopped job is tried again on its next update. If it takes too long twice in a row, it's suspended and tells you why. You can change the limit, or turn it off, with the new 'Time limit for working on a job' setting on the 'Shared' settings tab.
- For mod authors: interrupted work is continued, and the time limit applies, for every manager job, including those from other mods. If your job has settings it doesn't export, list them in ManagerJob.SettingsLeftOutOfExport. To let a job continue after loading a save too, implement IExposable on its work data. See the wiki's ManagerJob page.
- Thresholds that allow buildings, such as furniture or sculptures, have a new 'Count installed buildings' setting. Turn it on to count the buildings you've installed on the map as well as the packed ones, or off to count only packed ones. It's off for new jobs, and you can change that default on the 'Shared' settings tab. Existing jobs with 'Count all on map' on, which already counted installed buildings, start with it on.
- For mod authors: Trigger_Threshold.CountInstalledBuildings tells whether a job's threshold counts installed buildings, and Utilities.CountProducts, TryCountProducts and CountProductsCoroutine have overloads that take it. See the wiki's ManagerJob page.

### Changed

- Interrupting a manager no longer throws away the work done so far. Whether the colonist left to eat or sleep, was drafted or fled, or an AI manager lost power, the next colonist or AI manager to manage on that map continues where the work stopped. The job starts over if you change its settings or force an update in the meantime, or if nobody continues it within a day. It also starts over after loading a save, except for a Hunting, Forestry, Foraging, Mining, Production or Livestock job whose manager had already worked out what to do: it continues from there.

### Fixed

- Forestry jobs set to clear areas no longer take a very long time to finish when the area is large, such as the whole home area. The time now depends on how many of the plants you've allowed are in the area, not on the area's size. Fixes [#23](https://github.com/ilyvion/colony-manager-redux/issues/23).
- The Power tab no longer shows production as consumption, or fails to draw its contents, when the buildings of one type produce more than about 2.1 GW together, as is possible with some mods' generators. Such values are now shown as 2.1 GW.
- Colonists managing at a manager station now take breaks to eat and sleep instead of working until they starve or collapse. Colonists you ordered to manage hold out longer, until they're urgently hungry or very tired.
- Jobs no longer act on decisions that stopped applying while a manager was working on them. For example, they could mark an animal that had been tamed, a harvested plant that had yet to regrow or a chunk that was already stored, unforbid a corpse that started rotting, or queue a sterilization for an animal that was already sterilized.
- Deleting or suspending a job while a manager is working on it now stops the work right away. Previously, the manager would finish the job anyway, which could leave behind orders, such as hunting or harvesting designations, that no job was in charge of. The manager moves on to the next job that is due, if there is one.
- The progress bar of a colonist managing at a manager station no longer stops at 95% while the job's changes are being carried out, and the colonist now keeps gaining Intellectual experience during that time.
- Hunting, Forestry, Foraging and Mining jobs no longer leave their designations behind when they reach their target but the manager is interrupted before removing them. Previously, colonists kept working on those designations, taking your stock past the target.
- Mining jobs that control deep drills no longer log an error when one of the drills has been uninstalled.
- Mining jobs no longer report switching the same deep drill on or off every time they run while it is still waiting for a colonist to flick it.
- Manager logs that mention rocks or stone chunks no longer cause errors when loading a save, and clicking such an entry still takes you to the right place.
- Production jobs no longer set, and log that they updated, the allowed ingredients of the same bills again after every save. This affected recipes with fixed ingredients, such as components.
- Thresholds now count packed buildings, such as furniture waiting to be installed, as the building they are.
