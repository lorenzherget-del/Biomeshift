# Project Overview
- Game Title: First Game
- High-Level Concept: First-person forest exploration game.
- Players: Single player
- Target Platform: PC (StandaloneWindows64)
- Render Pipeline: URP (PC_RPAsset)
- Input System: Both New Input System and Legacy Input Manager

# Game Mechanics
## Core Gameplay Loop
The player explores a forest environment. The Pause Menu allows the player to pause the action, adjust settings, or restart/exit.

## Controls and Input Methods
- Keyboard (Escape) to toggle pause.
- Mouse to interact with UI buttons and sliders.

# UI
## Pause Menu Panel
- Layout: Vertical layout group for buttons.
- Buttons: Resume, Restart, Settings, Main Menu.
- Background: Semi-transparent dark panel.

## Settings Panel
- Slider: Mouse Sensitivity (0.1 - 10.0).
- Text: Value label for sensitivity (e.g., "2.00").
- Button: Back (returns to Pause Menu).

# Key Asset & Context
- `MenuManager.cs`: Handles UI logic, panel switching, and sensitivity updates.
- `GameSettings.cs`: Persists mouse sensitivity via PlayerPrefs.
- `Forest.unity`: The gameplay scene where the UI will be added.

# Implementation Steps
## 1. Create Canvas and Root UI Structure
- **Description**: Create a new Canvas named "PauseMenuCanvas" in the Forest scene. Add an EventSystem if missing. Add a root panel for the UI.
- **Assigned role**: developer
- **Dependencies**: None
- **Parallelizable**: No

## 2. Create Pause Menu Panel
- **Description**: Create a GameObject "PausePanel" under the Canvas. Add a dark background Image. Add a Vertical Layout Group. Add TMP buttons for Resume, Restart, Settings, and Main Menu.
- **Assigned role**: developer
- **Dependencies**: Step 1
- **Parallelizable**: Yes

## 3. Create Settings Panel
- **Description**: Create a GameObject "SettingsPanel" under the Canvas. Add a dark background Image. Add a TMP Text header "Settings". Add a Slider (0.1 - 10.0) for Mouse Sensitivity. Add a TMP Text for the sensitivity value. Add a TMP button for Back.
- **Assigned role**: developer
- **Dependencies**: Step 1
- **Parallelizable**: Yes

## 4. Attach and Configure MenuManager
- **Description**: Attach the `MenuManager` component to "PauseMenuCanvas".
  - Set `isMainMenuScene` to `false`.
  - Assign `PausePanel` to `mainPanel`.
  - Assign `SettingsPanel` to `settingsPanel`.
  - Assign the Slider to `sensitivitySlider`.
  - Assign the value label to `sensitivityValueText`.
- **Assigned role**: developer
- **Dependencies**: Steps 2, 3
- **Parallelizable**: No

## 5. Wire UI Events
- **Description**: 
  - Resume Button: `OnClick -> MenuManager.ResumeGame()`
  - Restart Button: `OnClick -> MenuManager.RestartLevel()`
  - Settings Button: `OnClick -> MenuManager.ShowSettings()`
  - Main Menu Button: `OnClick -> MenuManager.LoadMainMenu()`
  - Back Button (Settings): `OnClick -> MenuManager.ShowMainPanel()`
- **Assigned role**: developer
- **Dependencies**: Step 4
- **Parallelizable**: No

# Verification & Testing
1. **Manual Inspection**: Verify Canvas scaling and panel visibility in the Scene view.
2. **Component Check**: Ensure `MenuManager` fields are correctly assigned.
3. **Event Check**: Verify that each button has exactly one persistent listener assigned to the correct `MenuManager` method.
4. **Initial State**: Ensure `PausePanel` and `SettingsPanel` are disabled by default (the script handles visibility in `Start()`).
