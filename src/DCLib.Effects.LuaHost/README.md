# DCLib

DCLib is a C# library for implementing and managing the rules of a Digimon-inspired Trading Card Game.

The project aims to provide a reusable rules engine that handles game state, card effects, player actions, and game interactions independently of any particular client or user interface.

## Architecture

DCLib is designed around a separation of responsibilities:

- **Core Rules** – Implements the underlying game rules and execution logic.
- **Public API** – Provides a controlled interface for interacting with the rules engine.
- **Puzzle Handler** – Manages the lifecycle and execution of an individual game instance.
- **Client / Server** – Host the rules engine and provide the surrounding application functionality.

## Goals

- Provide a reusable and extensible rules engine.
- Support complex card effects and interactions.
- Keep game logic independent of presentation and client implementations.
- Support scripted card effects through Lua.
- Enable automated testing of game rules and interactions.

## Status

DCLib is currently under active development. APIs, architecture, and functionality are subject to change.