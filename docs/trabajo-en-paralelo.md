# Trabajar en paralelo sin chocar

Varios agentes (hilos) trabajan al mismo tiempo en MistakesLife, cada uno en su rama y su PR. Así trabajan también los equipos grandes: muchas personas en un mismo código, sin pisarse. Estas son las reglas.

## 1. Los archivos generados no se guardan en git

Dos archivos se arman solos a partir de `core/` y `packs/`:

| Archivo | Qué es |
|---|---|
| `unity/Assets/Plugins/MistakesLife/MistakesLife.Core.dll` | El núcleo compilado |
| `unity/Assets/MistakesLife/Resources/packs.bundle.json` | Todos los paquetes en un solo archivo |

Antes se guardaban en git, y como cada PR los cambiaba, dos PR al mismo tiempo **siempre** chocaban en ellos (pasó en el PR #213). Desde ahora están en `.gitignore` y se arman donde se necesitan:

- **En GitHub:** el APK de prueba y las capturas 3D los arman antes de abrir Unity. Las pruebas revisan que se puedan armar.
- **En el computador:** al abrir Unity, si faltan o si `core/` o `packs/` cambiaron después de la última copia (por ejemplo, después de un `git pull`), Unity los vuelve a armar solo (`Editor/Setup/CoreAutoExport.cs`, necesita el SDK de .NET 8). También se puede a mano: menú **MistakesLife → Actualizar núcleo y paquetes**, o `dotnet run --project tools/MistakesLife.UnityExport`.

Sus archivos `.meta` **sí** se guardan: Unity reconoce cada archivo por su `.meta`, y si cambiara, se romperían las referencias.

Si una rama vieja todavía tiene esos archivos y al ponerla al día git dice que chocan ("modified/deleted"), se resuelve una sola vez sacándolos de git:

```bash
git rm --cached unity/Assets/Plugins/MistakesLife/MistakesLife.Core.dll unity/Assets/MistakesLife/Resources/packs.bundle.json
git commit
```

Los modelos `.fbx` de Blender **sí** se guardan (GitHub no tiene Blender para rearmarlos), pero cada uno tiene su propio archivo por id, así que dos hilos solo chocan si tocan el mismo modelo.

## 2. Ramas cortas

- Una tarea = una rama = un PR pequeño. Mientras más corto vive un PR, menos tiempo tiene para chocar.
- Si una tarea es grande, se parte en pasos que se unen uno a uno (como D7a-1, D7a-2...).

## 3. Ponerse al día con `main` seguido

- Antes de empezar y antes de abrir el PR: `git fetch origin main && git merge origin/main`.
- Si `main` avanzó mientras el PR espera, se vuelve a unir `main` en la rama y se corren las pruebas otra vez.

## 4. Dueños por carpeta

Cada hilo es dueño de lo que crea. Si necesita tocar algo de otro hilo, avisa antes (por el coordinador) para que no lo cambien los dos a la vez.

| Zona | Quién la cuida |
|---|---|
| `packs/*/` y `core/` de un sistema (dinero, vivienda, salud, trabajo...) | El hilo de ese sistema |
| `unity/.../Scripts/` de una pantalla | El hilo que diseña esa pantalla |
| `Theme.cs`, `TextSize.cs`, `Fonts.cs`, `Pieces.cs` (piezas comunes) | El hilo de diseño de pantallas; los demás agregan, no cambian lo que ya existe |
| `tools/blender/modelos/<id>.py` | El hilo que creó ese modelo |
| `core/.../Saving/` y `CoreInfo.SaveFormatVersion` | Compartido: ver regla 5 |

## 5. Archivos que todos tocan

Algunos archivos los cambia casi todo PR. Para que choquen poco:

- **`docs/roadmap.md`:** cambia solo las filas de tu tarea; no reordenes ni reescribas secciones de otros.
- **Versión del guardado (`SaveFormatVersion`) y `SaveMigrations.cs`:** si dos PR suben la versión al mismo número, el que se une segundo toma el número siguiente al ponerse al día con `main`.
- **Tablas de idioma y listas largas en JSON:** agrega tus líneas en tu propio bloque o archivo cuando se pueda, no en medio de las de otro.

## 6. Antes de pedir que se una un PR

1. La rama está al día con `main`.
2. Pasan las pruebas rápidas (`dotnet test MistakesLife.sln --filter "Tipo!=MuchasVidas"`) y la fila "Pruebas de muchas vidas" en GitHub.
3. El resumen del PR dice qué cambió, en español simple.
4. Si agrega un módulo, un momento o una línea del diario, el resumen responde la lista de verificación de `docs/conexiones.md` (cómo se entera el jugador, dónde pasa, si se ve en 3D, si lo nota su gente).
