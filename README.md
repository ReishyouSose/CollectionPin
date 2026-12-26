# CollectionPin

CollectionPin displays and edits the manual map pins stored in `assets/CollectionInfo.json` and the manual containers stored in `assets/ContainerInfo.json`. These files are user-maintained data; builds copy them only when the deployed file does not already exist.

## Manual pin editing

With `General.DebugMode` enabled, use the map editing shortcuts to place, copy, delete, save, and reload manual pins. Press **Left Ctrl + Left Shift + F9** to preview all pins and container contents on the current map. The preview does not change save data or export pins.

Manual pins continue to use their configured map, island, collection state, extra conditions, and pin filters. Sea overview containers summarize the configured island pins.

When `DebugMode` is enabled while the map marker menu is open:

- **Ctrl + 1–9**, **Shift + 1–9**, or **Alt + 1–9** places a manual pin.
- **Delete** removes the pin nearest the placement marker.
- **Ctrl + 0** copies the nearest pin's data for the next placement.
- **Shift + 0** saves pins to `CollectionInfo.json`.
- **Alt + 0** reloads the manual pin and container JSON files.

## Build

Build without deploying to the game:

```powershell
dotnet build CollectionPin.csproj --no-restore -p:DeployPlugin=false
```
