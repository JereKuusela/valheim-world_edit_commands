# World Edit Commands

Adds new commands for advanced world editing.

Install on the admin client (modding [guide](https://youtu.be/L9ljm2eKLrk)).

Install also [Server Devcommands](https://valheim.thunderstore.io/package/JereKuusela/Server_devcommands/).

## Tutorials

- Basic usage + commands: <https://youtu.be/Bwkb3XadSl0> (28 minutes, created by StonedProphet)
- Structure Tweaks commands: <https://youtu.be/OaGO9Vis6uE> (16 minutes, created by StonedProphet)
- Spawner Tweaks commands: <https://youtu.be/mS59BMvR5vY> (22 minutes, created by StonedProphet)

## Commands

This mods add new commands. Most parameters are given as named parameters that have a "key=value" format (or just "key" if no value is needed). All of them are optional and can be put in any order. All keys and some values are case insensitive too.

Some parameters accept ranges with "key=min-max" format. This causes each affected object to randomly get a value within the range which allows creating some random variation.

Use the `alias` command to create new simpler commands. This should significantly reduce the amount of typing.

Remember to bind `undo` and `redo` commands for easier undoing. Recommended also to read the manual of Server Devcommands mod.

## Data

Advanced command for saving and loading object data.

See [data documentation](https://github.com/JereKuusela/valheim-world_edit_commands/blob/main/README_data.md).

## Object

Basic command for modifying objects.

The `undo`/`redo` system is supported by saving snapshots of the object.

Following parameters are available:

- `ammo=number`: Sets the amount of ammo for turrets.
- `ammoType=item`: Sets the ammo type for turrets. Throwables, magic weapons and enemy weapons ranged weapons seem to work. Arrows work too but instantly fall to the ground.
- `angle=degrees`: Direction of the rectangle when used with `rect`.
- `baby`: Prevents offspring from growing up.
- `center`: Sets `rotate` center point at player position.
- `center=x,z,y`: Overrides the player position and sets `rotate` center point.
- `chance=number`: Randomly filters included objects. For example 0.5 includes about half of the objects (50%).
- `creator=player id`: Sets the piece creator. Use 0 for no creator.
- `circle=number` or `circle=min-max`: Radius for included objects. If not given, the hovered object is only affected.
- `connect`: Includes entire structures by affecting connected pieces.
  - Use `id=` to limit the connections to specific piece ids. For example to affect only one section of a building.
  - Use `ignore=` to exclude specific piece ids from the connections.
  - Use `connect=id1,id2,...` to return specific piece ids without affecting the connections.
- `copy`: Copies the object id to clipboard.
  - Recommended to bind this to a key, if you use the command often.
- `damage=number`: Sets damage multiplier.
- `distant=true/false`: Sets if the object is loaded from further away than normally.
- `durability=number` or `health=number`: Sets the current durability for items, the current health for structures and the maximum health for creatures. Very high values like 1E30 turn the target invulnerable (including gravity for structures).
  - Note: Invulnerable objects without structure support take continuous damage which causes network traffic.
- `durability=number%` or `health=number%`: Sets the durabilty/health based on the max amount.
- `field=component,field,value`: Sets arbitrary component field. When using `id=` or hovering an object, the autocompletion shows only components for that object.
  - Multiple `field=` can be used in the same command.
  - Component name doesn't have to be fully written (best match is used).
  - Use `f=` as a shortcut for `field=`.
  - Create alias `alias sf spawn_object $$ f=$$ f=$$ f=$$ f=$$ f=$$` to quickly set multiple fields.
  - Note: This is vanilla compatible.
  - False, zero and empty values are removed on world load, unless World Edit Commands is also installed on the server.
- `filter=type,key,value`: Only selects objects with the given data value.
  - Multiple `filter=` can be used in the same command. Objects must match all of them.
  - See [data documentation](https://github.com/JereKuusela/valheim-world_edit_commands/blob/main/README_data.md/#Pattern_matching) for more info.
- `fuel=number`: Sets the fuel amount. Without number, prints the fuel amount.
- `from=x,z,y`: Same as the `center`.
- `height`: Maximum height from the `center` point (default is 1000 meters).
- `id=id1,id2,...`: List of included ids. Supports starts with, ends with or contains by using "*". Default is `*` that allows all objects which don't start with "_".
  - If `id=Player` is used, the command can target players.
  - However the player object ownership is not changed, so the changes may not affect other players.
- `ignore=id1,id2,..`: List of ignored ids. Supports starts with, ends with or contains by using "*"
- `info`: Prints information of objects.
- `level=integer`: Sets levels for creatures (level = stars + 1).
- `match=data`: Only selects objects with the given ZDO data.
  - See [data documentation](https://github.com/JereKuusela/valheim-world_edit_commands/blob/main/README_data.md/#Pattern_matching) for more info.
- `mirror`: Mirrors the position and rotation based on the player position. Always mirrors the x-axis.
- `move=forward,right,up`: Moves objects (meters). Static objects only update their position for other players when they leave the area.
- `origin=player|object|world`: Base direction for `move` and `rotate`. Default value `player` uses the player's rotation, `object` uses the objects rotation and `world` uses the global coordinate system (x=north/south,y=up/down,z=west/east).
- `persist=true/false`: Sets if the object is saved to the world file.
- `prefab=id`: Replaces the object with the given id.
- `radius=number` or `radius=min-max`: Radius for included objects. If not given, the hovered object is only affected.
- `rect=width,depth` or `rect=min-max,min-max`: Area for included objects. If not given, the hovered object is only affected.
- `remove`: Removes objects. Can't be used with other operations.
- `respawn`: Resets loot chests, pickables and spawn points.
- `rotate=yaw,roll,pitch`: Rotates objects (degrees). Static objects only update their rotation for other players when they leave the area.
- `rotate=reset`: Resets object rotation. Static objects only update their rotation for other players when they leave the area.
- `scale=x,z,y`: Scales objects (which support it). A single value sets all of the scales.
- `sleep`: Makes creatures fall asleep (that support it).
- `stars=integer`: Sets stars for creatures (stars = level - 1).
- `status=name,duration,intensity`: Adds a status effect. Note: These are not stored to the save file.
- `type=type1,type2,...`: Only selects objects with any of the given types.
  - Keywords `creature` (Humanoid) and `structure` (WearNTear) can be used instead of the actual type names.
- `unmatch=data`: Only selects objects without the given ZDO data.
  - See [data documentation](https://github.com/JereKuusela/valheim-world_edit_commands/blob/main/README_data.md/#Pattern_matching) for more info.
- `wild`: Untames creatures.

Additional style parameters:

- `chest=item id,variant`: Sets creatures to have this item as their chest (if supported).
- `helmet=item id,variant`: Sets creatures to have this item as their helmet (if supported).
- `left_hand=item id,variant`: Sets creatures to have this item on their left hand (if supported).
- `legs=item id,variant`: Sets creatures to have this item as their legs (if supported).
- `right_hand=item id,variant`: Sets creatures to have this item on their right hand (if supported).
- `shoulders=item id,variant`: Sets creatures to have this item as their shoulders (if supported).
- `utility=item id,variant`: Sets creatures to have this item as their utility (if supported).
- `visual=item id,variant`: Sets item stands to have this item (including enemy weapons). Not all items work without Item Stand All Items mod.

Note: Creatures reset their style when attacking.

### Examples: Object

- `object radius=50 move=-5-5,-5,5`: Randomly moves all objects within 50 meters.
- `object move=5`: Moves the targeted object 5 meters away from you.
- `object move=0,5 origin=world`: Moves the targeted object 5 meters towards east.
- `object prefab=Wolf`: Changes the targeted object to a wolf.
- `object rotate=90 center radius=10`: Rotates nearby objects around the player.
- `alias remove object remove id=$$`: Adds a command `remove [object id]` that removes the targeted object if it matches the given object id.
- `alias remove object remove id=*`: Adds a command `remove` that removes the targeted object without having to specify the id.
- `alias remove50 object remove radius=50 id=$$`: Adds a command `remove50 [object id]` that removes the given objects within 50 meters.
- `alias essential object tame health=1E30 radius=$$ id=$$`: Adds a command `essential [radius] [object id]` that tames and turns objects invulnerable within a given radius and with a given id. If radius and id is not given, then affects the hovered object.

## Spawner Tweaks / Structure Tweaks mods

See [tweaks documentation](https://github.com/JereKuusela/valheim-world_edit_commands/blob/main/README_tweaks.md).

## Spawn object

The `spawn_object [object id] [...args]` spawns objects to the world. The `undo`/`redo` system is supported by saving snapshots of the created objects.

Following parameters are available:

- `ammo=number`: Sets the amount of ammo for turrets.
- `ammoType=item`: Sets the ammo type for turrets. Throwables, magic weapons and enemy weapons ranged weapons seem to work. Arrows work too but instantly fall to the ground.
- `amount=integer`: Amount of spawned objects within a random radius. Items are autostacked.
- `baby`: Prevents offspring from growing up.
- `crafter=value` or `name=value`: Name of the crafter for items or name for tamed creatures (that support naming). Character _ is replaced with a space bar.
- `damage=number`: Sets the damage multiplier.
- `data=data1,data2,...`: Sets data from data entries or base64 encoded strings.
- `distant=true/false`: Sets if the object is loaded from further away than normally.
- `durability=number` or `health=number`: Overrides the current durability for items, the current health for structures and the maximum health for creatures. Very high values like 1E30 turn the target invulnerable (including gravity for structures).
- `field=component,field,value`: Sets arbitrary component field. The autocompletion shows only components for the spawned object.
  - Multiple `field=` can be used in the same command.
  - Component name doesn't have to be fully written (best match is used).
  - Use `f=` as a shortcut for `field=`.
  - Create alias `alias sf spawn_object $$ f=$$ f=$$ f=$$ f=$$ f=$$` to quickly set multiple fields.
  - Note: This is vanilla compatible.
  - False, zero and empty values are removed on world load, unless World Edit Commands is also installed on the server.
- `from=x,z,y`: Allows overriding the player's position for the command. Used by `redo` and can be useful for some advanced usage.
- `hunt=true/false`: Spawned creatures are in the hunt mode.
- `level=integer`: Spawned creatures have this amount of level (level = stars + 1).
- `persist=true/false`: Sets if the object is saved to the world file.
- `pos=forward,right,up`: Relative position (meters) from the player. If not given, the objects are spawned 2 meters front of the player. If y coordinate is not given, the objects snaps to the ground.
- `radius=number`: Maximum spawn distance when spawning multiple objects. Default is 0.5 meters.
- `rect=width,depth`: Spawns within a rectangle (half sizes) instead of a circle. Can't be used with `radius` or `to`. A range like `rect=5-10,10` creates a frame.
- `angle=degrees`: Rotation of the rectangle.
- `refPlayer=name`: Allows overriding the player's position with another player's position.
- `refRot=yaw,roll,pick`: Allows overriding the player's rotation for the command. Used by `redo` and can be useful for some advanced usage.
- `rot=yaw,roll,pick`: Relative rotation (degrees) from the player's rotation.
- `scale=x,z,y`: Scale for the spawned objects (which support it). A single value sets all of the scales.
- `stars=integer`: Spawned creatures have this amount of stars (stars = level - 1).
- `tame=true/false`: Spawned creatures are tamed.
- `to=x,z,y`: Distributes the objects between the player and target position.
- `variant=integer`: Style/variant for some spawned items.

Additional style parameters:

- `chest=item id,variant`: Spawned creatures have this item as their chest (if supported).
- `helmet=item id,variant`: Spawned creatures have this item as their helmet (if supported).
- `left_hand=item id,variant`: Spawned creatures have this item on their left hand (if supported).
- `legs=item id,variant`: Spawned creatures have this item as their legs (if supported).
- `right_hand=item id,variant`: Spawned creatures have this item on their right hand (if supported).
- `shoulders=item id,variant`: Spawned creatures have this item as their shoulders (if supported).
- `utility=item id,variant`: Spawned creatures have this item as their utility (if supported).

Note: Creatures reset their style when attacking.

### Examples: Spawn Object

- `spawn_object StatueCorqi rot=0-360 amount=10 radius=10`: Spawns 10 corqi status within 10 meters that have a random rotation. Undo/redo can be used to reroll the positions and rotations.
- `spawn_object Rock_4 scale=0.5-5 rot=0-360 amount=200 radius=100`: Spawns 200 rocks with a random rotation and a random scale.
- `spawn_object Wolf star=0-2 amount=5 radius=20`: Spawns 5 wolves with random stars from 0 to 2.
- `spawn_object PickaxeIron refPlayer=Jay`: Spawns an iron pickaxe at the position of a player called Jay.
- `alias spawn spawn_object $$ amount=$$ level=$$`: Upgrades the default `spawn` command with undo/redo.

## Spawn blueprint

Use `spawn_blueprint [blueprint name] [...args]` to place objects from a `.blueprint` or `.vbuild` file in `BepInEx/config/blueprints` or a subfolder. Enter the file name without its extension, replacing spaces with underscores. Autocomplete lists available names.

By default the blueprint is placed in front of you, facing the same direction. The command accepts the `spawn_object` placement options `amount`, `from`, `pos`, `radius`, `rect`, `angle`, `refPlayer`, `refRot`, `rot`, `scale`, and `to`. `scale` applies to supported pieces, not the spacing between them. Use `data` to apply a data preset on top of the saved piece data.

All objects placed by one command are undone or redone together. Saved terrain height and paint are not applied.

- `spawn_blueprint Watch_Tower rot=90`: Places the blueprint with a 90-degree turn relative to your facing.
- `spawn_blueprint Watch_Tower amount=3 from=100,200 to=140,200`: Places three copies evenly along a line, snapping their anchors to the ground.

## Spawn location

The `spawn_location [location id] [...args]` spawns Point of Interests to the world. The main difference to the `location` command is that the game saving doesn't get disabled and all parameters can be set. The `undo`/`redo` system is supported by saving snapshots of the created objects.

Following parameters are available:

- `seed=number`: Sets the result of randomized locations. If not given, the result is random.
- `dungeonSeed=number`: Sets the result of next dungeon generation. If not given, the result is random. If the location is not a dungeon, this will carry over to the next dungeon generation. Forcing dungeon seed randomize the dungeon room seeds (instead of being based on the room position).
- `from=x,z,y`: Allows overriding the player's position for the command. Used by `redo` and can be useful for some advanced usage.
- `pos=forward,right,up`: Relative position (meters) from the player. If not given, the location will be placed at the player. If y coordinate is not given, the location snaps to the ground.
- `rot=degrees`: Relative rotation (degrees) from the player's rotation.
- `center`: Moves the location away from the zone border, if needed, so it fits inside the zone of the player (or of `pos`). Same as the base game.
- `refRot=degrees`: Allows overriding the player's rotation for the command. Used by `redo` and can be useful for some advanced usage.
- `noundo`: Skips opening a separate undo action for this spawn.

### Examples

- `spawn_location DevHouse1`: Spawns a location at your position (snaps to the ground).
- `spawn_location DevHouse1 pos=10 seed=1`: Spawns a location 10 meters in front of you with a specific random outcome.
- `alias location spawn_location`: Upgrades the default command with undo/redo, no save breaking and support for extra parameters.

## Spawn vegetation

The `spawn_vegetation [...args]` spawns vegetation using the same rules as the world generation. The `undo`/`redo` system is supported.

The game's algorithm is copied for every loaded zone (64x64 meters) overlapping the radius, but only results inside the radius are kept. Zones that are not loaded are skipped.

Without `seed`, existing objects block the placement normally. With `seed`, the area is treated as empty (existing objects are ignored) and the unwanted results (not matching `id`, matching `ignore` or outside the area) are created temporarily so that they block later vegetation like in the game. This makes the result repeatable and, with `seed=world`, equal to the original vegetation (terrain changes still matter).

Without `id`, all vegetation is used. Both `id` and `ignore` support `*` wildcards and match both the prefab name and the vegetation name (some prefabs have multiple vegetation entries).

Following parameters are available:

- `id=id,id`: Only these vegetation.
- `ignore=id,id`: Skips these vegetation.
- `preset=name,name`: Uses vegetation from the presets instead of the game's vegetation. See below.
- `radius=number`: Radius of the area. A range like `5-20` creates a ring. Default is 10 meters.
- `rect=width,depth`: Rectangle area (half sizes) instead of a circle. A range like `rect=5-10,10` creates a frame. Can't be used with `radius`.
- `angle=degrees`: Rotation of the rectangle.
- `from=x,z,y`: Allows overriding the player's position. Used by `redo`.
- `refPlayer=name`: Uses the position of a player.
- `seed=number/world`: Makes the result repeatable and ignores existing objects. `world` uses the game's seed. If not given, the result is random.
- `density=number`: Multiplier for the amount of vegetation (the game's per-zone amounts and chances). Default is 1. With `seed`, a lower value gives a subset and a higher value adds to the same result.
- `biome=name,name`: Overrides the biome of the ground, so vegetation of that biome is spawned regardless of the real biome.
- `type=component`: Only vegetation with the given components (`structure`, `creature` or a component name like `Pickable`).
- `check=a,b`: Only the listed checks are used. By default all are used.
- `nocheck=a,b`: The listed checks are skipped.

Available checks: `altbiome`, `block`, `biome`, `altitude`, `vegetation`, `ocean`, `tilt`, `terrain`, `distance`, `forest`, `surround`, `clear`. Skipped checks still consume random numbers, so the placement positions stay the same.

### Examples

- `spawn_vegetation radius=30`: Fills the area with all vegetation that naturally fits there.
- `spawn_vegetation id=Pine_tree* radius=20 seed=1`: Places pines as if the area was empty, repeatably.
- `spawn_vegetation id=Pine_tree* radius=20 density=2 nocheck=forest,block`: Places twice as many trees outside forests and ignoring obstacles.
- `spawn_vegetation radius=20 biome=Meadows`: Spawns meadows vegetation anywhere.
- `spawn_vegetation radius=20 seed=world`: Recreates the original vegetation.
- `spawn_vegetation preset=birch_grove radius=30`: Spawns the vegetation from a custom preset.

### Presets

Presets are defined in `.yaml` files in the `config/vegetation` folder. The files are reloaded automatically.

Each entry can use `base` to copy an existing game vegetation (by vegetation or prefab name) and then override some fields. Without `base`, the game's defaults are used and `biome` defaults to all biomes. Amounts (`min` and `max`) are per zone, like in the game.

```yaml
- name: birch_grove
  vegetation:
    - base: Birch1
      max: 6
      groupSizeMax: 4
    - prefab: Pickable_Mushroom
      min: 2
      max: 5
      biome: Meadows, BlackForest
      maxTilt: 25
```

Available fields: `base`, `prefab`, `name`, `enabled`, `min`, `max`, `forcePlacement`, `scaleMin`, `scaleMax`, `randTilt`, `chanceToUseGroundTilt`, `biome`, `biomeArea`, `altBiome`, `blockCheck`, `snapToStaticSolid`, `minAltitude`, `maxAltitude`, `minVegetation`, `maxVegetation`, `surroundCheckVegetation`, `surroundCheckDistance`, `surroundCheckLayers`, `surroundBetterThanAverage`, `minOceanDepth`, `maxOceanDepth`, `minTilt`, `maxTilt`, `terrainDeltaRadius`, `maxTerrainDelta`, `minTerrainDelta`, `snapToWater`, `groundOffset`, `groupSizeMin`, `groupSizeMax`, `groupRadius`, `minDistance`, `maxDistance`, `inForest`, `forestTresholdMin`, `forestTresholdMax`.

## Terrain

The `terrain [...args]` command can create different shapes on top of the usual flattening and resetting. The `undo`/`redo` system is supported by saving snapshots of the terrain.

Note: The granularity of the terrain system is 0.5 meters.

Note: Terrain is only affected in loaded areas. You can use Render Limits mod to increase this area.

Following parameters are available:

- `angle=degrees`: Determines the direction. Cardinal directions like n, ne, e, se, s, sw, w and nw work as a value too. `last` uses the angle of the previous terrain command. Uses the player's direction if not given (45 degrees precision).
- `blockcheck`: Excludes terrain that is under structures or other objects. This can be used to create specific shapes.
- `blockcheck=on/off/inverse`:
  - on: Excludes terrain that is under structures or other objects.
  - off: All terrain is affected (default).
  - inverse: Only includes terrain that is under structures or other objects.
- `chance=number`: Randomly filters included terrain nodes. For example 0.5 includes half of the nodes (50%).
  - Range can be used to randomize the chance. For example 0.5-0.8 includes 50% to 80% of the nodes.
- `circle=number` or `circle=min-max`: Determines the radius of the affected terrain.
- `delta=meters`: Sets the difference from the original elevation. Without the parameter, resets terrain height changes.
- `from=x,z,y`: Overwrites the player's position. Allows fixing the current position for more precise editing. The y coordinate can be used to override the current ground height. Value `last` uses the center of the previous terrain command.
- `id=id1,id2,...`: List of included ids. Supports starts with, ends with or contains by using "*". Default is `*` that allows all objects which don't start with "_".
- `ignore=id1,id2,..`: List of ignored ids. Supports starts with, ends with or contains by using "*"
- `level=y`: Sets terrain height to the given y coordinate. If not given, uses the ground height below the player. Values `max`, `min` and `avg` (or with `_flat` suffix) use the highest, lowest or average height of the selected terrain.
- `no_undo`: Adds the changes to the previous undo step instead of creating a new one. Requires an updated Server Devcommands.
- `undo`: Restores only the selected area from the previous undo step. The step is not removed from the undo history. Can't be used with other terrain changes.
- `altitude`: Makes the y coordinates of `level=y`, `min`, `max` and `within` relative to the ocean level (y=30). Can't be used with `level` without a value.
- `lower=meters`: Lowers terrain by X meters. Same as `raise` when a negative value is used.
- `max=y`: Lowers terrain above the given y coordinate to the y coordinate.
- `min=y`: Raises terrain below the given y coordinate to the y coordinate.
- `offset=forward,right,up`: Moves the targeted position while still using the altitude of the player's position.
- `smooth=number`: Determines how gradually the changes are applied (from 0.0 to 1.0).
  - 1.0: All of the terrain gets reduced changes (except the very center).
  - 0.5: Half of the terrain gets reduced changes.
  - 0.0: No reduction (default).
- `paint=value`: Sets the terrain material (cultivated, grass, paved, lava and more).
- `paint=dirt,cultivated,paved,vegetation`: Sets custom terrain material (values from 0.0 to 1.0).
  - Vegetation value is automatically reversed for Ashlands so that value 0 applies lava (internally value 1 is lava).
  - This is needed to prevent default paints applying lava. You can use negative vegetation value to skip the biome check.
  - Value `*` can be used use the paint value of existing terrain. This allows only changing specific paint layers.
- `path`, `arc` or `curve`: Affects terrain along a route through the points given with `point` parameters.
  - path: Straight lines between the points.
  - arc: Circular arcs. The first arc passes through the first three points. Each next arc continues in the direction where the previous one ended and ends at the next point.
  - curve: Smooth curve that passes through every point.
  - These are separate operations that can be combined (for example `path arc`). Overlapping areas are only affected once.
  - `circle=number` sets the half-width with rounded ends. `rect=number` sets the half-width with flat ends. Ranges like `circle=2-3` only affect the edges.
  - `level` without a value follows the route height. Points without the y coordinate use the ground height.
  - `angle`, `offset`, `slope` and `step` are not supported.
- `point=x,z,y` or `p=x,z,y`: Adds a point to the route (use multiple times). The route starts at the first point. If `from` is given, it is used as the first point.
- `base=meters`: Goes past the dig limit by placing hidden terrain modifiers (`digg_v2`) as the base and fitting the exact heights on top with the regular terrain. The value is the maximum difference left for the regular terrain, so players can still dig about 8 minus this value. Without a value (or `auto`), it is picked automatically between 3 and 5 meters (up to 7 when that saves a lot of objects) and noise in the terrain is left to the regular terrain. Previous base objects fully inside the area are replaced. Can't be used with `reset`.
- `raise=meters`: Raises terrain by X meters. Same as `lower` when a negative value is used.
- `rect=width,depth` or `rect=min-max,min-max`: Determines the size of the affected terrain.
- `reset`: Resets terrain height and paint changes. Ignores `smooth` parameter.
- `slope=meters,angle`: Creates a slope centered at current position with a given height.
- `step=forward,right,up`: Calculates offset based on the radius (and slope height if given).
- `to=x,z,y`: Moves the affected terrain between the current position and this position. Determines angle, slope and circle/rect size automatically.
- `void`: Removes the terrain surface. Ignores `smooth` parameter.
- `within=min-max`: Only includes terrain that is within the given y coordinate range.

### Examples: Terrain

- `terrain level circle=10`: Sets terrain height within 10 meters (20 meters diameter) to the same level as below you.
- `terrain level terrain raise=4 rect=4 smooth=1 paint=paved`: Creates a pyramid.
- `terrain level raise=4 rect=4;terrain lower=4 rect=4 smooth=1 paint=paved`: Creates a pyramid shaped hole.
- `terrain slope rect=5 from=10,10 to=10,20`: Creates a slope between two positions (10 meters width).
- `terrain slope=5 rect=5 from=10,10 to=10,20`: Creates a 5 meter slope between two positions (10 meters width).
- `terrain level from=300,40,-500 rect=5,10000`: Creates a long leveled path. Walk along the path to load new areas and then use the command again to extend the path.
- `terrain from=-23,23 angle=e rect=5 slope=4`: Creates a slope rising towards east.
- `terrain from=-23,23 angle=e rect=5 slope=4 step=1 level`: Creates a level at the end of the slope.
- `terrain from=-23,23 angle=e rect=5 slope=4,e step=1,1`: Creates a slope at right side of the level rising towards south (east of east).
- `terrain from=-23,23 angle=e rect=5 slope=4 step=1,2,1 level`: Creates a level at the end of the slope. The last parameter of step is needed because the slope is not going to the original direction so it won't be raised automatically.
- `alias level terrain level circle=$$`: New command `level [value]` for easier leveling.
- `alias level_sq terrain level rect=$$`: New command `level_sq [value]` for easier leveling.
- `terrain curve p=1722,672,136 p=1751,696,123 p=1788,708,127 p=1816,665,146 level paint=paved rect=3`: Creates a smooth 6 meters wide paved road following the given heights.
- `terrain arc p=0,0 p=20,20 p=40,0 paint=dirt circle=2`: Paints a half circle arc.
- `terrain path p=0,0 p=0,50 p=50,50 raise=2 circle=1-2`: Raises edges of an L-shaped path.

## Mechanics

Any changes made by the mod are compatible with unmodded clients which adds some significant restrictions to some commands.

### Creature style

Creatures overwrite their style when they try to attack. So altering their style has mainly three uses:

- Decorating the training dummy since it never attacks.
- Decorating tamed creatures while ensuring they are safe.
- Initially decorating aggresive creatures (as long as it's ok that their style resets during the fight).

### Creature health

Creatures reset their maximum health if their current health equals the maximum health. To prevent this, the mod sets creature health slightly higer than the max health.

However this means that if the creature is damaged and let to heal back to full, its health may reset when the area is loaded.

- When creating combat scenarios, manually set enemy health if the scenario is not finished.
- When creating stronger tamed creatures, manually set their health after the combat is over (recommended to bind a key for this).

### Creature / structure invulnerability

Setting a very high health like 1E30 will make objects invulnerable. This is because the float variable type has a limited precision so small amounts of damage is rounded down to nothing. This may cause following:

- Lack of support doesn't break structures so build limits can be ignored (since lack of support only causes damage equal to the default max health).
- `killall` command doesn't kill some creatures (since it only deals very high damage to them).

### Dig limit

This mod doesn't unlock the terrain dig limit so all changes will still be capped by the limit (default is +- 8 meters). However the `terrain` command should be compatible with any mods affecting the dig limit.

The `base` parameter works around the limit by placing terrain modifiers that level the ground without the limit. Paint is only applied by the command itself. Terrain modifiers can't be placed outside the selected area so the edges of the selection may need more objects.

The command however supports going over the limit which can lead to unexpected results. For example if you lower terrain by 20 meters and then raise by 10 meters, the second command probably won't do anything because the result is still below the dig limit.

### Moving objects

Static objects only synchronize their position and rotation when loaded. This means that `object move` and `object rotate` commands won't instantly show for other clients. Instead they have to leave the area.

This shouldn't cause any issues unless objects are moved long distances (which might cause issues anyways).

## ZDO data keys

Most should be self-explanatory. More explanation will be added later.

### Vanilla keys

- `addedDefaultItems`:
- `ammo`: object ammo
- `alive_time`:
- `AmmoType`:
- `crafterID`:
- `crafterName`:
- `creator`:
- `durability`:
- `fuel`:
- `health`:
- `huntplayer`:
- `item`:
- `items`:
- `level`:
- `location`:
- `PlantTime`:
- `pose`:
- `quality`:
- `RandomSkillFactor`
- `scale`:
- `seed`:
- `sleeping`:
- `spawntime`:
- `spawnpoint`:
- `stack`:
- `tag`:
- `tamed`:
- `TamedName`:
- `text`:
- `variant`:

### Field keys

The field system adds `HasFields` to any object with custom fields.

The field system adds `HasFieldsXXX` for each component with custom fields. The XXX is the component name.

The field system adds `XXX.m_YYY` for each field where XXX is the component name and YYY is the field name.

### Modded keys

- `CL&LC effect`:
- `override_amount`:
- `override_attacks`:
- `override_biome`:
- `override_boss`:
- `override_collision`:
- `override_compendium`:
- `override_component`:
- `override_conversion`:
- `override_cover_offset`:
- `override_data`:
- `override_delay`:
- `override_destroy`:
- `override_discover`:
- `override_dungeon_enter_hover`:
- `override_dungeon_enter_text`:
- `override_dungeon_exit_hover`:
- `override_dungeon_exit_text`:
- `override_dungeon_weather`:
- `override_effect`:
- `override_event`:
- `override_faction`:
- `override_fall`:
- `override_fuel`:
- `override_fall`:
- `override_fuel_effect`:
- `override_globalkey`:
- `override_growth`:
- `override_health`:
- `override_input_effect`:
- `override_interact`:
- `override_item`:
- `override_item_offset`:
- `override_item_stand_prefix`:
- `override_item_stand_range`:
- `override_items`:
- `override_level_chance`:
- `override_maximum_amount`:
- `override_maximum_cover`:
- `override_maximum_fuel`:
- `override_maximum_level`:
- `override_max_near`:
- `override_max_total`:
- `override_minimum_amount`:
- `override_minimum_level`:
- `override_name`:
- `override_near_radius`:
- `override_output_effect`:
- `override_pickable_spawn`:
- `override_pickable_respawn`:
- `override_render`:
- `override_resistances`:
- `override_respawn`:
- `override_restrict`:
- `override_smoke`:
- `override_spawn`:
- `override_spawn_condition`:
- `override_spawn_effect`:
- `override_spawn_max_y`:
- `override_spawn_offset`:
- `override_spawn_radius`:
- `override_spawnarea_spawn`:
- `override_spawnarea_respawn`:
- `override_spawn_item`:
- `override_start_effect`:
- `override_text`:
- `override_text_biome`:
- `override_text_check`:
- `override_text_extract`:
- `override_text_happy`:
- `override_text_sleep`:
- `override_text_space`:
- `override_topic`:
- `override_trigger_distance`:
- `override_trigger_distance`:
- `override_trigger_noise`:
- `override_unlock`:
- `override_use_effect`:
- `override_water`:
- `override_wear`:
- `override_weather`:

## Credits

Thanks for Azumatt for creating the mod icon!

Sources: [GitHub](https://github.com/JereKuusela/valheim-world_edit_commands)

Donations: [Buy me a computer](https://www.buymeacoffee.com/jerekuusela)
