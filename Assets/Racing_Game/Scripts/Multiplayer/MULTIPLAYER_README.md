# Online Multiplayer (Photon PUN2)

## One-time setup
1. Import **Photon PUN 2** and paste your **App Id** in `PhotonServerSettings`
2. Use **Photon Resources cars** in `Race_Manager → playerPrefabs`:
   - `Realistic Car Controller Pro/Addons/Installed/Photon PUN 2/Resources/M3_E46`
   - `.../Resources/M3_E36`
3. Each player car root needs: `PhotonView`, `RCCP_PhotonSync`, `PhotonCarDriver`, `RCC_PlayerBridge`
4. Set car root tag to **Untagged** (not `Player`) — `PhotonCarDriver` sets `Player` at runtime for you only
5. Menu: **Racing → Setup Photon Car Prefabs** (fixes tags + observed components)

## Flow
1. **Garage** → Play Online → pick track + **different car** → Lobby
2. Create / Join room with **room code**
3. Both **Ready** → Host **Start Race** (loads the track)
4. On the track: wait for the pre-race screen → Host presses **F** or **Start** to begin the countdown for everyone

## Restart / exit (in race)
- **Restart** respawns all players on the **same track** (no scene reload) — every client destroys old cars and spawns again.
- After restart, wait for the pre-race screen, then the **host presses F** to start the countdown again.
- **Exit** leaves the Photon room and returns that player to Garage solo.

## Race finish (multiplayer)
- When any player completes the final lap, **all players** see the finish panel and all cars stop.
- Each player sees their own award based on their position on their screen.

## Test (2 players, 1 PC)
1. Build exe → Create Room
2. Unity Play → Join with room code
3. Pick **different cars in each window** before entering lobby (e.g. Car 1 vs Car 2)
4. In lobby, confirm the player list shows different car numbers before starting

**Same PC note:** `PlayerPrefs` is shared on one machine. Car choice is kept in memory per game window — do not rely on `PlayerPrefs` after garage; pick your car in each client before lobby.

## Important
- Set each car prefab `PhotonView` → **Ownership Transfer: Takeover** (or run **Racing → Setup Photon Car Prefabs**)
- RCC **auto-registers the last spawned car** as the player vehicle — multiplayer disables this so your own car keeps control
- `playerPrefabs` must be the **same Photon Resources prefabs** you configured in Inspector
- Do **not** mix Demo Content cars and Resources cars in the same array
- Rebuild exe after code changes

## Files
- `Assets/Racing_Game/Scripts/Multiplayer/*`
