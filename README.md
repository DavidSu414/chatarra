# Chatarra: El último protocolo

Run and gun 2.5D hecho en **Unity 6**. Guía a **R-07**, el último robot libre, por cinco sectores dominados por la IA **NEXUS**: rescata robots, consigue armas especiales, pilota el Mecha-Carrito y derrota a cinco jefes mecánicos.

**▶ Juega en el navegador:** https://davidsu414.github.io/chatarra/ — pulsa *Iniciar juego*. No hace falta descargar nada.

## Contenido del repositorio

| Carpeta | Contenido |
|---|---|
| `Assets/`, `Packages/`, `ProjectSettings/` | Proyecto de Unity 6 (6000.5) con el código fuente, escenas y prefabs |
| `Assets/Scripts/` | Scripts C# del juego |
| `Assets/Scenes/` | Escena `Juego` (arranque) y `Niveles/Nivel1` a `Nivel5` |
| `docs/` | Página web del juego (GitHub Pages) |
| `docs/game/` | Versión WebGL compilada (se juega en el navegador) |
| `docs/informe/` | Informe del proyecto: *High Concept Document* (PDF) |
| `docs/video/` | Trailer del juego (`trailer.mp4`) |

## Abrir el proyecto en Unity

1. Unity Hub → *Add → Add project from disk* → seleccionar esta carpeta (Unity 6000.5).
2. Abrir `Assets/Scenes/Juego.unity` y pulsar **Play**.
3. Para compilar la versión web: menú **Chatarra → Compilar versión web (WebGL)**. El resultado queda en `Builds/WebGL`; se copia a `docs/game/Build`.

## Controles

| Acción | Teclas |
|---|---|
| Moverse | A / D o flechas |
| Saltar (doble salto) | Espacio o Z |
| Disparar | J o X (W + J hacia arriba) |
| Agacharse / bajar de plataforma | S (+ Espacio) |
| Golpe | K o C |
| Granada | L o V |
| Cambiar arma | Q / E |
| Vehículo | F o Enter |
| Pausa | Esc o P |

## Publicar con GitHub Pages

1. Sube este repositorio a GitHub.
2. *Settings → Pages → Build and deployment → Source: Deploy from a branch*, rama `main`, carpeta **`/docs`**.
3. La página queda en `https://<usuario>.github.io/<repositorio>/`.

La versión WebGL está compilada con compresión Gzip y *decompression fallback*, así que funciona en GitHub Pages sin configurar el servidor. Los archivos grandes (`.wasm`, `.data` y el trailer) están divididos en partes de menos de 3,5 MB (`.part1`, `.part2`…) y la página los une en el navegador.

## Probar en local

Los navegadores no cargan WebGL desde `file://`. Usa un servidor local, por ejemplo:

```bash
cd docs
python -m http.server 8000
```

y abre `http://localhost:8000`.

## Créditos

Desarrollado por **David Suarez** — Universidad Privada del Valle, Ingeniería de Sistemas Informáticos (Sede La Paz), materia *Game Development*. Docente: Ing. Grover Soria Garcia. 2026.
