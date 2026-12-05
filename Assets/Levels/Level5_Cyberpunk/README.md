# Level 5 - CYBERPUNK FUTURE

Scene: `Assets/Scenes/Level5.unity` (fragment #5, index 4). Next: `Level6` (Viking Era, final).

Built by **ChronoShift > Level 5 owner > Rebuild Level 5** from `Scripts/Level5Layout.cs` (all positions).

## Enemies

- Cyberpunk Soldier (EnemyController): chases, electric baton, HP 50.
- Security Drone (`SecurityDrone.cs`): flies, keeps 5 units away, red wind-up then an AIMED shot (-10), HP 50.
- Boss: Rogue Cyber Commander (`CyberCommanderBoss.cs`, implements IBoss): HP 250, volleys of 3 aimed shots (-20),
  shock punch up close (-20), cooldown after each attack = attack window. Under 50%: 5-shot fan, faster.

## Traps (trickier than Egypt)

- Electric spikes (`ElectricSpikes.cs`): off / flicker / on. Panels with growing start delays = a running WAVE.
- Laser gates (`LaserGate.cs`): a beam from the ceiling. Two gates alternate: both are off only ~0.8 s. One shoots onto a platform over a pit.
- Moving platforms (`MovingPlatform.cs`): carry the player; two in a row over pit 2 (then a lift).
- 3 hydraulic crushers that slam one after the other (CrusherTrap.startDelay), a neon saw.
- Two checkpoints: middle (x 85.5) and boss (x 149).

Test it: `ChronoShift.exe -autotest5` runs `Level5Test.cs` (traps, enemies, boss, fragment, portal).
