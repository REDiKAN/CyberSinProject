# CyberSinProject Documentation

## Overview

**CyberSinProject** is a visual dialogue editing and playback system designed for Unity 6, inspired by mobile messenger interfaces. The project provides a comprehensive solution for creating, editing, and runtime execution of branching dialogues with support for multiple characters, multimedia messages, and multi-chat conversations.

## Key Features

### 1. Graph-Based Dialogue Editor
- Visual node-based editor for creating branching dialogue trees
- Intuitive drag-and-drop interface for dialogue flow design
- Support for complex conditional logic and branching paths
- Real-time preview of dialogue structure

### 2. Runtime Dialogue System
- Lightweight runtime engine for executing dialogues in-game
- Seamless integration with Unity's UI system
- Support for dynamic text rendering and message animations
- Configurable typing effects and message delays

### 3. Character Management
- Multi-character support with individual avatars and profiles
- Character-specific styling and message bubbles
- Dynamic character switching during conversations
- Support for character emotions and states

### 4. Multi-Chat Support
- Multiple concurrent chat sessions
- Chat room management and switching
- Persistent chat history
- Group conversation support

### 5. Multimedia Messages
- Text messages with rich formatting
- Image attachments
- Audio message support
- Custom message types extensibility

## Project Structure

```
CyberSinProject/
├── Assets/
│   ├── Scripts/           # Core C# scripts
│   │   ├── Editor/        # Editor tools and custom inspectors
│   │   ├── Runtime/       # Runtime dialogue system
│   │   └── Data/          # Data structures and SO assets
│   ├── UI/                # UI prefabs and layouts
│   ├── Resources/         # Runtime resources
│   └── Settings/          # Project configuration assets
├── Documentation/         # This documentation folder
├── ProjectSettings/       # Unity project settings
└── Packages/              # Unity package dependencies
```

## Technical Requirements

- **Unity Version**: Unity 6 or later
- **Scripting Backend**: IL2CPP or Mono
- **UI System**: UI Toolkit (recommended) or UGUI
- **Minimum API Level**: .NET Standard 2.1

## Getting Started

### Installation
1. Clone the repository into your Unity project's `Assets` folder
2. Open the project in Unity 6
3. Navigate to `Window > CyberSin > Dialogue Editor` to open the editor

### Basic Usage
1. Create a new dialogue asset via the editor
2. Add nodes and connect them to build your dialogue tree
3. Configure character profiles and message content
4. Use the runtime API to start dialogues in your scenes

### Example Code
```csharp
// Start a dialogue
DialoguePlayer.Play(dialogueAsset, targetCanvas);

// Subscribe to dialogue events
DialogueManager.OnMessageSent += HandleMessageSent;
DialogueManager.OnDialogueComplete += HandleDialogueComplete;
```

## Architecture

### Core Components
- **DialogueGraph**: Data structure representing the dialogue tree
- **DialogueNode**: Base class for all node types (message, choice, condition)
- **DialoguePlayer**: Runtime engine for executing dialogues
- **CharacterProfile**: Character configuration and appearance data
- **MessageView**: UI component for displaying individual messages

### Data Flow
1. Dialogue assets are created and edited in the Graph Editor
2. Data is serialized to ScriptableObject assets
3. At runtime, DialoguePlayer loads and interprets the graph
4. Messages are rendered through the UI system with configurable effects

## Extensibility

The system is designed to be easily extended:
- Custom node types can be added by inheriting from `DialogueNode`
- New message types can be registered via the `MessageFactory`
- UI themes can be customized through USS stylesheets
- Additional storage backends can be implemented for dialogue persistence

## License

[Add your license information here]

## Contributing

[Add contribution guidelines here]

## Support

For issues and feature requests, please open an issue on the project repository.
