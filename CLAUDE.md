# Xenia Manager – port nativo per Linux

Fork di [xenia-manager/xenia-manager](https://github.com/xenia-manager/xenia-manager) (C#, GPL-3.0) per farlo girare **nativamente su Linux**, gestendo le build Linux native di Xenia (AppImage Vulkan) invece di passare per Wine/Proton.

Rispondi all'utente in italiano. Utente GitHub: `Shuren81`. Il fatto che il codice sia scritto con l'AI non è un problema.

## Stato attuale (2026-12-18)

- Fase 0 fatta: fork `Shuren81/xenia-manager` clonato in questa cartella, remote `upstream`, branch di lavoro `linux-native` (da `2462a2b`, v5.0.1). `main` resta allineato a upstream.
- .NET SDK 10.0.405 in `~/.dotnet` (non nel PATH): `export DOTNET_ROOT=~/.dotnet PATH=~/.dotnet:$PATH`.
- `dotnet build`: 0 errori, 0 avvisi. `dotnet test`: 1130 ok, 0 falliti (dalla Fase 4; prima 5 falliti per presupposti Windows nei test (backslash come separatore nei test path traversal Stfs/Zar, `\0` nei nomi file, NTFS, path di soli spazi), non bug Linux, ora esclusi su Linux).
- L'app parte su Linux fino al dialogo di benvenuto senza eccezioni.
- Fase 1 fatta (commit `f19baf17`): su Linux `AppPathResolver.ResolveBaseDirectory` restituisce `~/.local/share/XeniaManager` (`$XDG_DATA_HOME`). `BaseDirectory()` quindi è la cartella **dati**, non quella dell'eseguibile: chi cerca file accanto all'exe deve usare `Path.GetDirectoryName(Environment.ProcessPath)` (fatto in `NavigationService.ResolveBigScreenPath`; `AppPaths.ManagerExecutable` su Linux è `$APPIMAGE` o l'apphost accanto al binario).
- I test usano `tests/XeniaManager.Tests/TestEnvironment.cs` (ModuleInitializer) per tenere i dati accanto ai binari di test, mai nel vero `~/.local/share/XeniaManager`.
- Lanciare l'app con l'apphost `source/XeniaManager/bin/Debug/net10.0/XeniaManager` (serve `DOTNET_ROOT=~/.dotnet`).
- **Xenia Canary AppImage (912a647) verificato:** con `portable.txt` accanto all'AppImage usa come storage root la cartella dell'AppImage (config `xenia-canary.config.toml`, `content/`, `cache*/`, `xenia.log` lì). Nessun flag necessario: il layout portable di upstream va bene. Gira senza problemi FUSE su Mint. Effetto collaterale: crea `xenia_canary-window.desktop` e un'icona in `$XDG_DATA_HOME/applications` e `icons`. Ignora SIGTERM (`timeout` non basta). Processi: il pid avviato diventa Xenia (`comm=AppRun`, exe nel mount `/tmp/.mount_xenia_*`); un figlio FUSE ha il nome `xenia_canary_linux.AppImage` e vive finché Xenia è aperto. `Process.Kill()` sul pid avviato è pulito; uccidere anche il processo FUSE lascia mount orfani (`fusermount3 -uz`).
- Steam Controller nuovo (puck `28de:1304`): Xenia (SDL 3.4.2 nell'AppImage) lo legge direttamente da hidraw, senza Steam e senza modifiche; serve solo il pad acceso (spento, il puck appare solo come mouse/tastiera). Il pad virtuale Xbox di Steam (`28de:11ff`) è ignorato da SDL salvo `SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD=1`. Verificato in gioco dall'utente.
- L'utente ha già un `~/.local/share/Xenia` (Xenia nativo usato a novembre 2026): non toccarlo.

### Decisioni prese
- Distribuzione: **AppImage + tar.gz** (stesso output di `dotnet publish -r linux-x64 --self-contained`). Niente `.deb`: impedirebbe il self-update senza root/repo apt.
- Dati del manager su Linux in **`~/.local/share/XeniaManager`** (unico punto: `AppPathResolver.ResolveBaseDirectory`), mai accanto all'eseguibile (nell'AppImage è un mount read-only).

### Prossimi passi (piano a fasi)
- Fase 2 fatta e provata dall'utente nell'app (install, avvio di un gioco, check update, disinstallazione: tutto ok). Punti toccati: `ReleaseService.ToLinuxCanary` (URL), `ArchiveExtractor.InstallAppImage` (copia+chmod+rename atomico, punto unico per install/update/redownload), `XeniaPaths.Canary` (nome AppImage), `ProcessUtilities.GetProcessName` (nome con estensione su Linux), `ManagePage.axaml` (`{OnPlatform}` nasconde Netplay/Mousehook). Wine/admin/registro erano già gestiti da upstream.
- Noto ma non fatto: l'"emulatore custom" ricava il nome della config dall'eseguibile (`GameItemViewModel` ~1029, `XeniaSettingsPageViewModel` ~193/356): con un'AppImage darebbe `xenia-canary-linux.config.toml`.

- Fase 3 fatta e provata dall'utente: `ConfigUiSettings.AllSettings` su Linux toglie sezione D3D12, `render_target_path_d3d12` e `d3d12` dal backend GPU (vale per app, config per gioco e BigScreen); fallback `notepad` solo su Windows (`catch ... when IsWindows`); in `ManagePage.axaml` "Unified content folder" nascosto su Linux e gruppo Content Management visibile solo con Xenia installato. Non gestito: una config con `gpu = "d3d12"` (copiata da Windows) mostra la tendina vuota.

- Fase 4 fatta e provata dall'utente (AppImage avvia Xenia e il gioco, pad incluso): `packaging/linux/build.sh` (publish self-contained linux-x64 → `publish/linux/xenia_manager_linux.tar.gz` + `.AppImage`; serve `appimagetool` nel PATH o `APPIMAGETOOL=`; installato in `~/.local/bin/appimagetool`), nessun job CI: l'utente **non vuole GitHub Actions** per i pacchetti (il workflow `build_linux.yml` è stato tolto dopo una run riuscita). Release: build in locale con `build.sh`, poi caricare i due file con `gh release create <tag> publish/linux/xenia_manager_linux.AppImage publish/linux/xenia_manager_linux.tar.gz --repo Shuren81/xenia-manager`, solo dopo conferma dell'utente (è pubblica). I 5 test con presupposti Windows sono `[Platform(Exclude = "Linux")]`: su Linux `dotnet test` è tutto verde. BigScreen **non** è nel pacchetto (cerca `XeniaManager.BigScreen.exe`): Fase 5.

- Fase 5 (provata dall'utente passo per passo):
  - 5a BigScreen incluso nell'AppImage (pubblicato nella stessa cartella), nome senza `.exe` su Linux; BigScreen trova da solo la cartella dati perché `BaseAppLocator` non trova `XeniaManager.exe`.
  - 5b scorciatoie `.desktop` (`ShortcutManager.CreateDesktopEntry`, eseguibile, icona `Icon.ico` convertita in PNG con SkiaSharp, fallback `applications-games`); menu "Crea scorciatoia" visibile su Linux (`_supportsShortcuts`).
  - 5c scorciatoie Steam: `FindSteamInstallPath` cerca `~/.steam/root`, `~/.steam/steam`, `~/.local/share/Steam`, Flatpak (la prima con `config/loginusers.vdf`). Steam dell'utente è in `/opt/steam-dati/debian-installation`. Steam viene chiuso forzatamente e riaperto (come upstream).
  - Cache database: `DatabaseHttpClient.DefaultCacheDirectory` impostato all'avvio di entrambe le app a `AppPaths.DatabaseCacheDirectory` (dentro l'AppImage è read-only).
  - 5d self-update: su Linux `ReleaseService` legge `api.github.com/repos/Shuren81/xenia-manager/releases/latest` (asset `xenia_manager_linux.AppImage`, un solo canale); versione = InformationalVersion data-commit; l'update sostituisce `$APPIMAGE` con rename atomico e chiede conferma prima di riavviare. Senza `$APPIMAGE` (tar.gz) dà errore e va aggiornato a mano.
- Release pubblicata: `2026-12-18-721b159` (la prima, `f593903`, è stata cancellata: aveva i pulsanti bloccati nella domanda di riavvio, tag compreso). Il tag della release deve essere uguale al `VERSION` usato da `build.sh` (default `data-commit7`), altrimenti il self-update vede sempre un aggiornamento.

1. Prossimo: 5e Xenia Edge (non è in version.json: API GitHub di xenia-edge, asset `xenia_edge_linux.AppImage`).

## Bug di Xenia Canary su Linux (dicembre 2026)

- Fable II, Dante's Inferno, Dead Rising: crash all'avvio, `PhysicalHeap::AllocRange translated address … misaligned` (heap 0xE0000000 senza offset host su pagine da 4 KB). Segnalato in xenia-canary/xenia-canary#1386.
- Saints Row, Saints Row 2, Banjo N&B, Bionic Commando, Diablo III, Terminator Salvation: `abort` all'uscita di un thread, causato da `-static-libgcc` nella CI Linux ufficiale (personality statica + `libgcc_s` di sistema).
- Correzioni (provate) nel fork `Shuren81/xenia-canary`, branch `linux-fixes` (da `912a647`). Sorgente e build in `~/xenia-build/xenia-canary` (Clang 20; serve `VULKAN_SDK=~/xenia-build/fake-vulkan-sdk` perché lo `spirv-opt` di sistema non ha `--canonicalize-ids`). Binario corretto: `~/xenia-build/xenia_canary.fixed`.
- Pull request aperte (2026-12-18): xenia-canary/xenia-canary#1387 (memoria, branch `linux-memory-alignment`) e #1388 (CI `-static-libgcc`, branch `linux-ci-shared-libgcc`), basate su `17df8cb`. Fable II provato in gioco con il binario corretto: ok, ma la patch "1920x1080 Resolution" dà grafica a bande senza `edram_tile_count` esteso (disattivata in `~/XeniaCanaryTest`).
- Profilo Windows `E030000000D8EC45` (salvataggi Fable II/Saints Row) copiato nella versione Linux e impostato come `logged_profile_slot_0_xuid` in tutte le config.

## Posizione del maintainer upstream

- Issue #598 (set 2026) chiusa *NOT_PLANNED*: il supporto Linux è "strictly through Proton/Wine" perché Xenia Manager si concentra sulle build Windows di Xenia.
- #429 simile; #299 (lug 2025): "Eventually yes, but right now Windows is the priority".
- Progetto molto attivo → il fork deve restare facile da riallineare. **Regola di design:** concentrare le differenze Linux in pochi punti (un servizio/astrazione di piattaforma, `OperatingSystem.IsLinux()` in punti isolati), non modifiche sparse. Così si fa `git merge upstream/main` senza dolore e, se il maintainer cambia idea, si propone come PR.

## Architettura upstream

Soluzione `Xenia Manager.sln`, tutti i progetti `net10.0` (nessun `-windows`), `Directory.Build.props` in radice:

- `source/XeniaManager` – app desktop (Avalonia 12.1.1 + FluentAvaloniaUI, MVVM, `ViewModels/Pages/...`)
- `source/XeniaManager.BigScreen` – modalità TV/controller
- `source/XeniaManager.Core` – logica: `Installation/` (XeniaService, ManagerService, InstallationHelper), `Manage/` (GameManager, ShortcutManager), `Constants/` (XeniaPaths, AppPaths, Urls), `Utilities/` (ReleaseService, DownloadManager, PlatformUtilities, SecurityUtilities)
- `source/XeniaManager.Files` – formati file (archivi via SharpCompress, Steam shortcuts.vdf, ecc.)
- `source/XeniaManager.Database`, `source/XeniaManager.Logging` (NLog)
- `tests/XeniaManager.Tests`
- CI: `.github/workflows/build_job.yml`, `build_release.yml`, `create_release.yml`

Dipendenze già multipiattaforma: Avalonia, SkiaSharp, SDL3-CS (controller), Tmds.DBus.Protocol (solo Linux!), SharpCompress, NLog. **Zero `DllImport`.** Alcuni guard `!OperatingSystem.IsLinux()` già presenti in `ViewModels/Pages/ManagePageViewModel.cs` (righe ~320, 583, 874).

## Come arrivano le build di Xenia

Gli URL non vengono dall'API GitHub ma dal JSON del database:
`https://xenia-manager.github.io/database/data/version.json` (fallback raw.githubusercontent, vedi `Core/Constants/Urls.cs`; letto da `Core/Utilities/ReleaseService.cs`, tipi in `Core/Models/ReleaseCache.cs` → `ReleaseType`).

Il JSON contiene **solo URL Windows**:
- `xenia.canary` → `.../xenia-canary/xenia-canary/releases/download/<tag>/xenia_canary_windows.7z`
- `xenia.netplay.stable|nightly` → `xenia_canary_netplay_windows.zip` (AdrianCassar)
- `xenia.mousehook.standard|netplay` → `xenia_canary_mousehook_windows.7z` (marinesciencedude)
- Nessuna voce per Xenia Edge.

Build Linux disponibili davvero:
- **Canary**: la stessa release ha anche `xenia_canary_linux.AppImage` (verificato sul tag `912a647`, 2026-12-16). Su Linux basta sostituire `xenia_canary_windows.7z` → `xenia_canary_linux.AppImage` nello stesso URL, oppure interrogare l'API GitHub della release.
- **Edge** (xenia-edge): ha `xenia_edge_linux.AppImage` (release 20261218.1). Non è in version.json.
- **Netplay / Mousehook**: build Linux da verificare; probabilmente non esistono → su Linux nasconderle o disabilitarle nella UI.
- Le build Linux sono **solo Vulkan** (niente D3D12): le opzioni di config GPU vanno adattate.

Progetto di riferimento: [xenia-360/Xenia360](https://github.com/xenia-360/Xenia360) (Rust+Slint, launcher Linux nativo) sceglie gli asset in `src/emulator/download.rs` righe ~80-81 (`xenia_canary_linux.AppImage`, `xenia_edge_linux.AppImage`).

## Punti Windows-specifici da portare

| File | Problema | Su Linux |
|---|---|---|
| `Core/Constants/XeniaPaths.cs` (~166, 172, 177) | eseguibili fissi `xenia_canary.exe`, mousehook, netplay | nomi per OS: `xenia_canary_linux.AppImage`, `chmod +x` dopo il download |
| `Core/Installation/XeniaService.cs` + `ReleaseService.cs` | scaricano ed estraggono `.7z`/`.zip` | AppImage: nessuna estrazione, solo salvataggio + permesso di esecuzione |
| `Core/Constants/AppPaths.cs:43`, `BigScreen/Constants/AppConstants.cs:11` | `XeniaManager.exe` | nome eseguibile Linux |
| `Core/Manage/ShortcutManager.cs` (~452) | `.lnk` via `Microsoft.Win32` | file `.desktop` in `~/.local/share/applications` |
| `Files/SteamShortcutsFile.cs:731` | percorso/eseguibile Steam Windows | `~/.steam/steam/userdata/<id>/config/shortcuts.vdf` (anche Flatpak: `~/.var/app/com.valvesoftware.Steam/...`) |
| `Core/Installation/InstallationHelper.cs` | Registry (già con guard `IsWindows`) | verificare che il guard copra tutto |
| `Core/Utilities/PlatformUtilities.cs` | rileva Wine/Proton | da nativo non deve credere di essere sotto Wine |
| `Core/Utilities/SecurityUtilities.cs` | controllo admin | saltare su Linux |
| `ViewModels/Pages/XeniaSettingsPageViewModel.cs:450` | apre config con `notepad.exe` (fatto, Fase 3) | `xdg-open` (o `Process.Start` con `UseShellExecute=true`) |
| `ViewModels/Pages/AboutPageViewModel.cs` (~233-266) | self-update con `taskkill`, backup `.exe`, script | updater Linux (sostituire l'AppImage/il binario e rilanciare) |
| `Services/NavigationService.cs:28` | riferimento Windows-specifico, da controllare | — |

Comando utile per ritrovarli: `grep -rn "\.exe\|Registry\|Microsoft.Win32\|taskkill\|notepad\|IsWindows\|IsLinux" --include=*.cs source`

## Pacchettizzazione e CI

- Upstream pubblica solo `xenia_manager.zip` (Windows).
- Per Linux: `dotnet publish -r linux-x64 --self-contained` (+ eventualmente `-p:PublishSingleFile=true`), poi tar.gz e/o AppImage.
- Il self-update del fork deve puntare alle release del fork, non a quelle upstream (`version.json` di upstream non avrà mai build Linux del manager).

## Ambiente di test (PC dell'utente)

- Linux Mint, kernel 7.0, Ryzen 7 5800X, 31 GB RAM, RTX 3070 Ti 8 GB, driver NVIDIA open 595.112.07 (Vulkan OK).
- Attenzione: la GPU ha avuto crash Xid 79 (dicembre 2026). Un freeze durante i test con Xenia può dipendere dalla GPU, non dal codice.
- C'è già un vecchio sorgente di xenia-canary in `~/xenia-canary` (non è una build, ignorarlo).
- Oggi l'utente usa Xenia Manager Windows via Wine/Proton: non toccare quella installazione né le sue cartelle di giochi/salvataggi.

## Comandi sudo

Il classificatore di Claude blocca i comandi sudo: proponili all'utente e faglieli lanciare nel suo terminale.
