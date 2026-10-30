# Portlight

*A calm harbor tycoon for iOS and Android.* Dock ships, unload containers with cranes, stack the yard, ship cargo out by truck and rail, and grow a quiet cove into the busiest port on eight coasts.

![Target frame (M0)](Docs/target-frame-m0.png)

> Status: **pre-production (M0)**. Target frame above: Blender-modelled assets rendered in Unity with the custom minimal shaders (no UI yet).

## Highlights
- **Premium minimal art direction**: soft single-sun lighting, coloured shadows, muted palette, orthographic isometric camera. No outlines, no cartoon proportions.
- **Shifting-bottleneck simulation**: throughput is the slowest link (berths, cranes, yard, customs, haulage), and the bottleneck moves as you invest.
- **Decision moments over passive idling**: VIP ships, reefer cargo against the clock, storms and fog, customs inspections, plus optional 2-5 second touch interactions.
- **Respectful monetization**: rewarded ads only (no forced interstitials), transparent odds, no paid random boxes.
- **Long-term meta**: 8 harbor cities, franchise prestige with a permanent upgrade tree, 32 captains, expeditions, seasons and weekly events.

## Tech
- Unity 6.4 (URP, mobile), C#; data-driven design with ScriptableObjects.
- Pure C# economy and simulation core, covered by EditMode tests; visuals sync from the simulation with pooling and GPU instancing.
- Custom URP shaders: `Tolak/Minimal` (wrapped half-Lambert, tinted shadows, height gradient, fog) and `Tolak/Gokyuzu` (gradient sky).
- Scene authoring is scripted (Editor C# builders) and driven from the command line via the Unity CLI, so every scene is reproducible.
- Models in Blender; Git LFS for binary assets.

## Repository layout
```
Assets/_Portlight/   Scripts · Data · Art · Audio · Scenes · UI · Shaders
Docs/                Game design document (Turkish), concept frames
```

## Roadmap
| Milestone | Scope |
|---|---|
| M0 | Setup, naming, final-quality target frame |
| M1 | Core slice: ship → crane → yard → truck → register, bottleneck, save, offline |
| M2 | Decision moments, touch interactions, first-time user experience |
| M3 | Meta: captains, franchise, quests, second city |
| M4 | Rewarded ads, in-app purchases, season pass, audio, polish, cities 3-4 |
| M5 | Soft launch (Türkiye), analytics, store listing |
| M6 | Global launch |

---
© 2026 Abdullah Tolak / Tolak Studio. All rights reserved.
