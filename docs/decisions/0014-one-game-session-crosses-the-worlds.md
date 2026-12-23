# ADR-0014: One game session crosses the worlds and carries the battle configuration

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: `openspec/changes/add-vs-character-select/design.md` (section 6), answers of the coordinator of 2026-12-23

## Context

The VS menus choose two teams, the battle plays in another world, and the result screen in a third. CasaEngine clears a world
when another one is loaded by name, so nothing in a world can hand over the teams or the winner. The engine has no object
that belongs to the game rather than to a world, such as the Game Instance of Unreal or an autoload of Godot.

## Decision

- `BattleConfiguration` is all a battle receives: two teams, who directs each, the arena and the difficulty. The VS mode is
  not a field: it follows from the two controllers.
- `GameSession` is the only object that lives across the worlds. It holds the configuration, the last result, the last VS mode
  and the six places, and it alone asks for the next world. A request made while a world change is pending is ignored.
- It is registered in `CasaEngineGame.Services` by the first `GameSession.Of(game, readDefault)`. No static variable is used.
- The names of the worlds are in `GameWorlds`, the arenas in one function.
- Nothing of the session is saved to the disk. Chance comes from a `System.Random` given by the caller.

## Consequences

- A battle world opened alone, without the menus, plays the default configuration.
- The rules are tested without a game: the session receives the function that changes the world.
- The editor plays in one game object for its whole life: the session of a Play is still there at the next Play.
- A service whose type comes from the gameplay assembly keeps that assembly in memory, so the editor may be unable to unload it
  after a Play. A session owned by the engine would remove these two limits; the engine does not have one yet.
