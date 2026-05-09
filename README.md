# The Adventure

Acest proiect a fost realizat pentru materia .NET folosind ProjectSkeleton și .NET 10.

---

## Descriere joc

Proiectul realizat se numește **The Adventure** și reprezintă un joc 2D de tip *top-down adventure*, dezvoltat în limbajul C# folosind biblioteca SDL prin intermediul framework-ului Silk.NET.

Scopul jocului este colectarea comorilor de pe hartă, evitând în același timp inamicii care urmăresc jucătorul. La fiecare comoară colectată scorul crește, iar periodic apar noi inamici, ceea ce face jocul mai dificil.

Jocul include:

* sistem de mișcare pentru jucător;
* coliziuni cu pereții;
* inamici care urmăresc jucătorul;
* sistem de vieți;
* sistem de scor;
* high score salvat pe disk;
* efecte sonore;
* sistem de pauză;
* ecran de Game Over;
* restart joc.

---

## Funcționalități implementate

* game loop complet (input → update → render);
* input pentru tastatură;
* coliziuni între player, pereți și inamici;
* spawn pentru comori și inamici;
* sistem de dificultate progresivă;
* salvare și încărcare high score între rulări;
* efecte sonore pentru colectare și damage;
* meniu de pauză;
* condiție de Game Over;
* restart joc.

---

## Controale

* W / A / S / D – deplasare
* Săgeți – deplasare
* P – pauză
* R – restart după Game Over

---

## Build & Run

```bash
dotnet build
dotnet run
```

Proiectul a fost testat pe Windows folosind .NET 10.

---

## Tehnologii utilizate

* C#
* .NET 10
* Silk.NET SDL
* ImageSharp
* Visual Studio 2022

---

## Concepte C# utilizate

În cadrul proiectului au fost utilizate:

* programare orientată pe obiect;
* clase și interfețe;
* LINQ;
* async/await;
* custom exceptions;
* colecții și liste de entități;
* salvare și încărcare fișiere pe disk.

---

## Screenshot

![Gameplay](Screenshots/gameplay.png)

---

## AI Usage Summary

ChatGPT a fost utilizat pentru:

* explicații legate de C# și SDL;
* debugging și rezolvarea unor erori;
* sugestii pentru structurarea codului;
* implementarea unor funcționalități precum high score, efecte sonore și sistemul de pauză.

Detaliile complete despre utilizarea AI se află în fișierul `AI_USAGE.md`.

---

## Surse asset-uri

* Heart icon:
  https://www.onlygfx.com/wp-content/uploads/2021/02/6-pixel-heart-4.png

* Background texture:
  https://files.idyllic.app/files/static/3273725

* Enemy and player sprites:
  Zombie Apocalypse Tileset
  https://ittaimanero.itch.io/zombie-apocalypse-tileset

* Sound effects:
  https://pixabay.com/sound-effects/search/
