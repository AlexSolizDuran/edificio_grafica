# Simulacro de incendio en la FICCT

Juego en primera persona para el **Segundo Parcial** de Gráfica. El jugador está en el
edificio de la FICCT cuando suena la alarma: debe evacuar, ayudar a las personas heridas,
cumplir una misión extra y llegar al punto de encuentro del patio antes de que el fuego y
el humo se lo impidan.

- **Escena del juego:** `Assets/ficct_v1.unity`
- **Ejecutable Windows:** `Builds/Windows/SimulacroFICCT.exe`
- **Motor:** Unity 6 (6000.4.9f1), URP, Input System, AI Navigation.

---

## Controles

| Acción | Tecla / botón |
|---|---|
| Moverse | `W` `A` `S` `D` |
| Mirar | Ratón |
| Correr | `Shift` |
| Agacharse (recibe menos daño de humo) | Mantener `C` |
| Saltar | `Espacio` |
| Interactuar (recoger extintor, abrir puertas, ayudar heridos, guiar desorientados) | `E` |
| Usar extintor | Clic izquierdo |
| Recargar extintor | `R` |
| Reiniciar al morir | `R` |
| Reiniciar desde la pantalla de resultados | Botón **Reiniciar** |

---

## Objetivo y misiones

1. **Evacuar** el edificio y llegar al **punto de encuentro** del patio
   (`28, -3.05, 29`), en la zona sur.
2. **Salvar a 3 personas heridas** (una en el baño del P1, una en la oficina incendiada
   del P2 y una en el aula grande del P4). Se acercan con `E` y siguen al jugador hasta la
   salida.
3. **Misión extra:** cerrar la puerta del aula incendiada del P2 (`E`) para frenar el
   avance del humo.
4. **Opcional:** guiar a la persona desorientada del pasillo del P2.

El simulacro es **exitoso** si el jugador sigue vivo, llega al patio y rescató a las 3
personas. La puerta y la persona desorientada suman misiones, pero no son obligatorias
para el éxito. Al terminar se muestra tiempo de evacuación, personas salvadas, misiones
cumplidas y el resultado, con opción de reiniciar.

---

## Cómo ejecutar

### Desde el ejecutable
Abrir `Builds/Windows/SimulacroFICCT.exe`. No requiere Unity.

### Desde Unity
1. Abrir el proyecto con Unity **6000.4.9f1**.
2. Abrir `Assets/ficct_v1.unity`.
3. Pulsar **Play**.

> `Assets/ficct.unity` es la escena/base original del usuario y **no** se modifica. La
> escena de entrega es `Assets/ficct_v1.unity`.

---

## Mapa del escenario

- **PLANTA BAJA (y = -3):** biblioteca, baños, oficinas, escalera, pasillo y salida
  principal al sur. Incluye la **salida de emergencia** del este (puerta doble junto a la
  biblioteca, x = 34).
- **PISO 1 (y = 0):** aulas, baños, oficina y escalera.
- **PISO 2 (y = 3):** aulas, oficina incendiada (misión de puerta) y pasillo.
- **PISO 3 (y = 6):** aulas y escalera.
- **PISO 4 (y = 9):** aula grande, laboratorio de cómputo, pasillo y escalera.
- **Patio (exterior sur/este):** punto de encuentro del simulacro.

El jugador inicia en el aula grande del **P4**, en `(32.5, 9, -33)`, mirando hacia el
interior del aula.

### Aulas y accesibilidad

- Cada aula común tiene **8 conjuntos de mesa + silla** (por debajo del máximo de 10),
  distribuidos en dos columnas junto a los muros. Queda un **pasillo central de 1.65 m a
  1.85 m**, una zona de entrada libre de 1.5 m y el ancho de puerta completo.
- El **Aula Grande del P4** se redujo de 60 a **10 sillas**, pegadas a las paredes
  exteriores, para dejar el resto del salón libre.
- Los fuegos de las aulas se ubican junto a muros/esquinas, no en los pasillos, para no
  bloquear la evacuación. El del laboratorio de cómputo del P4 se enciende **al sonar la
  alarma (0 s)**, en el rincón junto a la puerta del aula, así que se ve y se puede apagar
  nada más entrar (con el extintor del pasillo del P4).
- En cada piso hay **4 personas patrullando dentro de dos aulas comunes** (aula este y
  aula oeste) y **2 personas en el Aula Grande**; se les ve antes de la alarma y salen al
  sonar. El diseño permite circular a personas con movilidad reducida, sillas de ruedas,
  adultos mayores o niños: sin escalones dentro del aula, giros amplios y circulaciones
  despejadas.

---

## Dónde está implementado cada requerimiento

| Requerimiento del enunciado | Dónde está |
|---|---|
| Edificio de 4 pisos + planta baja, aulas y laboratorio | `Assets/ficct_v1.unity` (raíces `PLANTA_BAJA`, `PISO1`…`PISO4`; laboratorio de cómputo en P4) |
| Escalera transitable | `Escalera` / `Escalera (1)` + `Descansos_Escalera` + rampas de navegación y `NavMeshLink` (`Assets/Editor/RepararEscaleras.cs`) |
| Patio como punto de encuentro | `PuntoEncuentro` en `(28, -3.05, 29)`; exterior y cerco en `Assets/ficct_v1.unity` |
| Al menos 2 salidas, una de emergencia | Salida principal sur del pasillo de PB y salida de emergencia este junto a la biblioteca (x = 34, z ≈ -5.5) |
| Colisiones coherentes y límites del escenario | Colliders del edificio/prefabs + `Assets/Scripts/LimiteEscenario.cs` |
| ≥ 20 personas con NavMesh en distintos pisos | 38 personas (`Assets/Editor/ConstruirPersonas.cs`): PB 7, P1 8, P2 8, P3 7, P4 8; 18 patrullan dentro de aulas |
| Actividad propia antes de la alarma | `PersonaEvacuando` en estado `Paseando` con rutas de patrulla por piso y por aula |
| Aulas accesibles y con muebles limitados | `Assets/Editor/ReorganizarAulas.cs`: 8 mesas/sillas por aula, 10 sillas en el Aula Grande, pasillos libres ≥ 1.65 m |
| Alarma → evacuación al punto de encuentro | `GestorEmergencia.IniciarEmergencia()` → `PersonaEvacuando.Evacuar()` |
| Velocidades y rutas variadas | Velocidades 1.0–2.45 m/s, esperas y rutas A/B por piso |
| Al menos una persona desorientada | `Desorientada_P2` (camina en círculos hasta que se la guía con `E`) |
| Al menos 3 personas atrapadas/heridas que siguen con `E` | `Herido_P1_Bano`, `Herido_P2_Oficina`, `Herido_P4_AulaGrande` |
| Misión extra: cerrar puerta para frenar humo | `PuertaAbrible` con `esPuertaPrincipal`; `GestorMisiones.RegistrarPuertaCerrada()` → `HumoAmbiente.FrenarHumo()` |
| Pantalla de resultados con tiempo, salvadas, misiones, éxito/fracaso y reinicio | `Assets/Scripts/Emergencia/GestorResultados.cs` |
| Extintor recogible con `E`, raycast y partículas | `ExtintorRecogible`, `ExtintorJugador`; prefab `Assets/Prefabs/Extintor.prefab` |
| Fuegos pequeños apagables y grandes no | `Fuego.RecibirChorro()` comprueba `TamanioFuego`; 5 pequeños y 2 grandes. El de la puerta del baño del P1 bloquea la salida del herido hasta apagarlo: el extintor es necesario para ganar |
| Duración ~8 s y recarga con `R` | `ExtintorJugador.capacidadMaxima = 8`, recarga con `R` |
| Propagación del fuego y humo con temporizadores/corrutinas | `GestorEmergencia.SecuenciaPropagacion()` (igniciones a 0/0/5/20/35/50/65 s; los fuegos del P4 y de la puerta del baño del P1 van a los 0 s, al sonar la alarma) y `HumoAmbiente` |
| Humo daña más de pie que agachado | `SaludJugador`: `danoHumoDePie = 2`, `danoHumoAgachado = 0.35` (quemadura al tocar fuego: 8/s durante 1 s); solo dentro del edificio |
| Ruta bloqueada con `NavMeshObstacle` + carve y recálculo | `RutaBloqueada` en `(27, -3, 13)` activada a los 90 s; `GestorEmergencia.ActivarBloqueo()` espera el carve y llama `PersonaEvacuando.RefrescarDestino()` |
| Señalización Shader Graph por estado | 10 `SenalSalida` con `SenalSalidaEstado` (`_Estado`: normal, emergencia, bloqueada); `Assets/Shaders` |
| Luces normales se cortan y quedan las de emergencia | `LucesAlarma.Activar()`: apaga 21 luces normales, enciende 15 de emergencia, baja el sol y activa 2 balizas rojas |
| Repositorio Git con historial | Este repositorio (commits por avance) |
| Build Windows funcional | `Builds/Windows/SimulacroFICCT.exe` (Mono, x86_64) |
| README con controles, misiones y mapeo | Este archivo |
| Video de 2–3 minutos | Ver guion sugerido al final |

---

## Arquitectura del sistema

- **`GestorEmergencia`**: línea de tiempo de la emergencia (alarma, ignición de fuegos,
  aviso y bloqueo de ruta).
- **`DirectorEmergencia`**: activa humo, luces de emergencia y señales al sonar la alarma;
  pone en rojo la ruta principal antes del bloqueo.
- **`PersonaEvacuando`**: patrulla, evacuación, rescate, seguimiento y desorientación con
  `NavMeshAgent`.
- **`Fuego`**: encendido/apagado, crecimiento con el tiempo, obstáculo de navegación y
  chorro del extintor.
- **`ExtintorRecogible` / `ExtintorJugador`**: recogida con `E`, raycast y partículas,
  capacidad y recarga.
- **`SaludJugador`**: daño por fuego y humo (de pie/agachado), muerte y reinicio.
- **`GestorMisiones` / `GestorResultados`**: contadores, HUD y pantalla final.
- **`HumoAmbiente`**: densidad de niebla creciente (se frena al cerrar la puerta).
- **`SenalSalidaEstado`**: cambio de estado del material Shader Graph de las señales.

### Prueba automática realizada

Se ejecutó una prueba en **Play Mode** que acelera la emergencia y valida la cadena
completa. Resultado: **26/26 comprobaciones OK** (`PRUEBA_AUTOMATICA PASS`):

- alarma y propagación de los 7 fuegos;
- humo activo, 15 luces de emergencia y señal en rojo;
- bloqueo de ruta a tiempo;
- extintor apaga fuego pequeño y no apaga fuego grande;
- 3 heridos pasan a seguir al jugador y se contabilizan los 3 rescates;
- cierre de puerta y pantalla de resultados con título de éxito;
- daño de humo de pie mayor que agachado.

Además se verificó por script que las **38/38 personas** tienen ruta completa al punto de
encuentro, con cobertura NavMesh en PB…P4 y ruta a la salida de emergencia este. También
se validaron las **30 aulas** (28 aulas comunes + los dos salones del Aula Grande):
muestreo NavMesh, ruta desde el pasillo y ancho libre mínimo de **1.65 m**, con **0 aulas
por encima de 10 muebles**.

---

## Compilar el ejecutable

Con Unity cerrado y el módulo **Windows Build Support (Mono)** instalado:

```bash
Unity -batchmode -quit -executeMethod ConstruirWindows.Run \
  -projectPath . -logFile build.log
```

El script `Assets/Editor/ConstruirWindows.cs` deja el ejecutable en
`Builds/Windows/SimulacroFICCT.exe`.

---

## Guion sugerido para el video (2–3 min)

1. **0:00–0:20** — Presentación: escena, edificio de 5 niveles y objetivo.
2. **0:20–0:50** — Recorrido por el P4: aula grande y laboratorio de cómputo; mostrar
   personas patrullando.
3. **0:50–1:15** — Suena la alarma: luces normales se apagan, quedan las de emergencia y
   las señales cambian; el humo empieza a crecer.
4. **1:15–1:45** — Bajar por la escalera, recoger el extintor con `E` y apagar un fuego
   pequeño con clic izquierdo; mostrar que el fuego grande no se apaga.
5. **1:45–2:15** — Rescatar a los heridos con `E`, guiar a la desorientada y cerrar la
   puerta del aula incendiada.
6. **2:15–2:40** — Ruta bloqueada a los 90 s: las personas recalculan; usar la salida
   principal o la de emergencia.
7. **2:40–3:00** — Llegar al patio, mostrar la pantalla de resultados y reiniciar.

---

## Notas

- El humo solo daña dentro del edificio; en el patio ya se está a salvo.
- La salida principal queda bloqueada a los 90 s; la salida de emergencia del este sigue
  disponible.
- `Assets/ficct.unity` se conserva intacta (md5 `6fff5861f58f5b9a8d268c3cfc14694b`).
