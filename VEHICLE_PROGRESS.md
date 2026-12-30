# Vehicle expansion

## 1 · Ranger exterior, cockpit, materials
Five distinct Blender 4.3.2 vehicles are built from editable bevelled meshes. Every FBX was imported back into Blender and checked for UV coordinates, materials, finite geometry, named pivots and four LOD collections. Shared 2048px atlas maps supply color, tangent normal and packed metal/AO/smoothness. Original authored foley loops and one-shots are in Resources/Drive.

## 2 · Drive physics
`DriveCar` uses Rigidbody and four WheelColliders for road vehicles, with fixed-step torque, gears, ABS/TCS, anti-roll, terrain friction and suspension. The two motorcycles use their own wheel layout and balance torque. Target speeds are data values, not measured results. Vehicle damage is represented by health, engine performance, glass, lamps, tires and bonnet displacement.

## 3 · Entry and controls
Operations V2 creates a deterministic parking plan. A 1,000 seed verification checked determinism, five vehicle types, clear spawn area and parking overlap. Runtime has a final Physics ground/obstruction check. E enters/exits after a safe-position check; WASD/Space drive, V cameras, F lights, H horn, I ignition, C rear view, J automatic/manual and Q/R gears. Fuel uses G at stations or one carried can; T repairs at a station or with the carried kit. Input System gamepad bindings are conditionally compiled.

## 4 · Cockpit, HUD, sound, maps
Cockpit first-person, third-person, hood, and cinematic views, steering hands, gauges, rear camera, vehicle HUD, map markers, original motor and surface sounds, dust/water spray and pooled tracks are wired. FPS HUD, controller, weapon and camera return on exit. Setup menu is idempotent and builds five prefabs, LOD groups, mesh assets, wheel colliders and material links.

## 5 · Verification and limits
Blender exported and re-imported five FBX files. Four LOD mesh groups and vehicle pivots passed their checks. The deterministic parking harness passed 1,000 seeds with 10,459 vehicle placements. C# files pass a tree-sitter syntax scan. Unity Editor/PhysX is unavailable here, so prefab construction, compilation against this project, actual handling, input-system configuration and performance remain untested. Run `Tools > Sniper Game > Setup Vehicles` in Unity, then exercise operations V2 on PC. The Rider is an on-demand visual clone of the project's existing Scout rig. No AI, combat damage values or story vehicle behavior were changed.
