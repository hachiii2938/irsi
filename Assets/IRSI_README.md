# IRSI Unity 3D Prototype Demo

## Quick Start

1. **Setup Scenes**: Run `IRSI > Setup All Scenes` (if not done yet)
2. **If nothing displays**: Run `IRSI > Force Rebuild All Scenes` to clear and rebuild all scenes
3. **Build Settings**: Ensure all scenes are in Build Settings, with MainMenuScene first (index 0)
4. **Play**: Press Play to start

## Game Flow

| Step | Scene | Action |
|------|-------|--------|
| 1 | Main Menu | Shows IRSI title |
| 2 | First Visit | Shows welcome message, click title to enter character setup |
| 3 | Character Setup | Fill personal info -> Clothing customization -> Complete |
| 4 | Main Menu (Return) | Click "Start Game" to enter main island |
| 5 | Main Island | WASD to move, press E near bulletin board to open menu |
| 6 | Activity Area | Walk into ActivityEntrance to enter |
| 7 | Bulletin Board | Character Setup / Today's Mood / Message Board |
| 8 | Test Main Menu | Open TestMainMenuScene, click "Enter Island" to skip setup |

## Main Island Controls

- **Move**: WASD or arrow keys
- **Bulletin Board**: Press **E** when near to open menu
- **Activity Area**: Walk into ActivityEntrance cube
- **Return**: Click "Return to Island" or press ESC in Activity Area

## Testing

- **Full Flow**: Start from MainMenuScene, first time enters character setup
- **Quick Test**: Open TestMainMenuScene, click "Enter Island" to skip setup
- **Reset Progress**: Click "Reset Progress" in TestMainMenuScene to clear PlayerPrefs
