# 🍄 Mushroom Forest — A 3D Musical Exploration Game

> An immersive Unity 3D experience where every step through a glowing mushroom forest plays music.

**Team:** NeuroBurst (10 members)  
**Engine:** Unity 6 (6000.5.3f1) · Universal Render Pipeline  
**Platform:** Windows / Mac / Linux

---

## ✨ Features

### Mushroom Forest
- **150+ procedurally placed mushrooms** spanning 5 unique cap shapes (Dome, Wide, Bell, Pointy, Wavy)
- **16 color palette** with per-mushroom emission glow and point lights
- **Cluster groups** of 4–9 same-colored mushrooms that grow together naturally

### Proximity Sound System
- Mushrooms **play a tone when the player walks within 3.5m**
- Each mushroom has a unique frequency on the **pentatonic scale** — always sounds pleasant, never dissonant
- Bell-wave synthesis: fundamental + 2nd/3rd harmonics with smooth attack and release envelope

### Cluster Harmony
- Mushrooms within a cluster are tuned to **chord intervals**: root, major 3rd, perfect 5th, minor 7th, octave
- Walking through a cluster triggers a **natural chord** as each mushroom activates in sequence
- Root note is randomly chosen per cluster from 11 pentatonic roots across 2 octaves

### Visual Effects
- **Glow pulse** animation per mushroom (randomized speed and phase)
- **Burst flash** on sound trigger — mushroom briefly glows 4× brighter
- Bob and slow rotation for ambient life
- White polka-dot spots and optional ring frill for variety

---

## 🎮 How to Play

1. Open `SampleScene` in Unity and press **Play**
2. Move with **WASD** / arrow keys
3. Walk close to mushrooms — they light up and sing
4. Find clusters of the same color for chord harmony

---

## 🗂 Key Scripts

| Script | Purpose |
|--------|---------|
| `MushroomForestSpawner.cs` | Procedural placement of 150 deco mushrooms + 16 harmony clusters |
| `DecoMushroomAnim.cs` | Per-mushroom animation, proximity sound trigger, glow burst |
| `MushroomNote.cs` | 8 hand-placed melody mushrooms with note assignment |
| `MushroomGameSetup.cs` | Scene initialization and player setup |
| `MelodyChallenge.cs` | Melody challenge mini-game system |

---

## 🔧 Tech Stack

- **Unity 6** with Universal Render Pipeline (URP / Lit shader)
- Procedural **sine-wave audio synthesis** (no audio files required)
- Runtime `AudioClip.SetData()` for per-mushroom tone generation
- `Physics.Raycast` / `Vector3.Distance` for proximity detection

---

## 🚀 Setup

```bash
git clone https://github.com/NeuroBurst/My3DGame.git
```

1. Open in **Unity 6.x**
2. Open `Assets/Scenes/SampleScene.unity`
3. Press **Play** — mushrooms spawn automatically

To re-generate the forest: select `MushroomForestSpawner` in the Hierarchy → Inspector → right-click the component → **Spawn Mushroom Forest**

---

## 👥 Team

Built by **NeuroBurst** — a 10-person indie game studio.

---

## 📄 License

MIT License — see [LICENSE](LICENSE) for details.
