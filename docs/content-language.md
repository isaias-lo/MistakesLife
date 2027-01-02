# Cómo escribir eventos y semillas

Los eventos y semillas se escriben en JSON dentro de cada paquete:

```
packs/<paquete>/
  pack.json
  country.json    ← solo en paquetes de país
  seeds/*.json    ← lista de tipos de semilla
  events/*.json   ← lista de eventos
  news/*.json     ← noticias del mundo (temblores, temporales, crisis, elecciones)
  chapters/*.json ← títulos que las líneas del diario le dan al año (capítulos)
  lang/es.json    ← textos que ve el jugador (clave → texto), uno por idioma
```

Al cargar, el juego revisa todo y avisa **todos** los errores juntos, con el id del evento o semilla donde están (condición mal escrita, semilla que no existe, id repetido, campo desconocido…). La integración continua carga los paquetes del repositorio en cada PR.

## Textos (lang/)

Ningún texto para el jugador va dentro de los eventos: se usan **claves** (`evento.primer_dia_colegio`, `opcion.paes.copiar`, `diario.primeros_pasos`) y la frase va en `lang/es.json`:

```json
{
  "evento.primer_dia_colegio": "Primer día de primero básico. Mochila nueva, delantal y un poco de miedo.",
  "opcion.colegio.amigo": "Te sientas al lado de alguien que también está solo."
}
```

Los textos se pueden repartir en subcarpetas por tema (`lang/familia/es.json`): el idioma es el nombre del archivo.

El validador exige que **toda clave usada exista en español** (`es`): textos de eventos y opciones, claves de `diario('...')`, nombres de país, ciudad, comuna y etapas, y `diario.<etapa>`. Otros idiomas (`en.json`, `pt-BR.json`) pueden faltar: se muestra el español mientras tanto.

### Variantes por país (`es-CL`, `es-AR`)

Un mismo texto se dice distinto en cada país ("pega" en Chile, "laburo" en Argentina). El texto general va en `es` con palabras que se entiendan en todos lados, y el paquete del país lo cambia en su variante:

- El país dice qué variante usa en `country.json`: `"variantes_idioma": { "es": "es-CL" }`.
- El paquete del país trae `lang/variante/es-CL.json` (el idioma es el nombre del archivo) con **solo** los textos que cambian.
- Una variante solo puede cambiar textos que ya existen en `es`: si trae una clave nueva, el validador avisa.
- El juego elige solo la variante del país donde vive el jugador (`LifeSession.Text`); lo que la variante no tenga sale de `es`.

## País (country.json)

```json
{
  "id": "pais.chile",
  "moneda": "CLP",
  "peso_nacimiento": 1,
  "edad_madre_min": 18,
  "edad_madre_max": 42,
  "dos_apellidos": true,
  "nombres": { "femeninos": ["Sofía"], "masculinos": ["Mateo"], "apellidos": ["González", "Muñoz"] },
  "ciudades": [
    { "id": "ciudad.santiago", "peso_nacimiento": 1, "comunas": [
      { "id": "comuna.puente_alto", "peso_nacimiento": 568, "nivel_hogar_min": 15, "nivel_hogar_max": 60 }
    ] }
  ],
  "etapas_educacion": [
    { "id": "etapa.chile.basica", "edad_desde": 6, "edad_hasta": 14, "obligatoria": true }
  ]
}
```

- `peso_nacimiento`: qué tan probable es nacer ahí (sirve la población real, por ejemplo en miles).
- `al_azar_del_jugador` (falso si falta): si el país entra en "Al azar" de la ficha de Nueva vida. Los países que lo tienen salen todos con la misma probabilidad (decisión de Isaias del 06-12-2026: Chile y Argentina mitad y mitad); dentro del país mandan los `peso_nacimiento` de ciudades y comunas, que son los nacimientos reales (ver el `SOURCES.md` de cada país).
- `hemisferio_norte` (falso si falta): si el verano del país es en junio, julio y agosto. Decide la luz de la escena 3D en cada mes.
- En el país mismo, `peso_nacimiento` (1 si falta) elige en qué país se nace. Con 0 nadie nace ahí por azar: solo se juega eligiéndolo (`new LifeSession(contenido, semilla, "pais.argentina")` o `--pais pais.argentina` en el simulador). Sirve mientras un país todavía no tiene sus eventos de vida.
- `nivel_hogar_min`/`max`: rango del nivel socioeconómico (0 a 100) de un hogar de esa comuna.
- `etapas_educacion`: en orden, sin solaparse; `edad_hasta` no se incluye.
- `inicio_ano_escolar`: día-mes en que empiezan las clases (`"04-03"` en Chile). Ese día, cada año, quien va al colegio arma su horario del año nuevo. Opcional.
- `fin_ano_escolar`: día-mes en que terminan las clases (`"13-12"`); desde ahí hasta `inicio_ano_escolar` son las vacaciones de verano. `vacaciones_invierno`: `{ "desde": "23-06", "hasta": "04-07" }` (los dos días incluidos). Con eso, `jugador.en_clases` dice si esa semana hay clases. Opcionales.
- `curso`: cómo es un curso del colegio: `alumnos` (cuántos, contándote), `con_nombre` (con cuántos tienes trato: tienen nombre y aparecen en los momentos), y probabilidades de 0 a 1: `cambio_profe_jefe` (de un año al otro, 0.3 si falta), `siguen_al_cambiar_etapa` (de básica a media, 0.4), `cambios_por_ano` (alguien se va y llega alguien nuevo, 0.3) y `profes_mujeres` (0.7). En `etapas_educacion`, `"curso": true` marca las etapas en que se va a un curso (en Chile, básica y media). Esas etapas pueden tener `ramos` (`[{ "id": "ramo.chile.ingles", "desde": 5 }]`: en qué cursos de la etapa se tiene, de 1 en adelante; el nombre va en el idioma del país; `"prueba_escrita": false` si sus notas no vienen de pruebas que se estudian, como Educación Física, y entonces no se anuncia como momento) `promocion` (formas de pasar de curso; basta una: `{ "reprobados": 1, "promedio_minimo": 4.5 }`; sin ninguna siempre se pasa) y `asistencia_minima` (D5a3: de 0 a 1; en Chile 0.85. Quien falta más días sin estar enfermo, con `jugador.faltar(n)`, repite aunque sus notas alcancen: `diario.notas.repitio_asistencia`).
- `escala_notas`: `{ "minima": 1.0, "maxima": 7.0, "aprueba": 4.0, "decimales": 1, "notas_por_ano": 10 }` (notas por ramo en un año). Sin ella no hay notas. Cómo se llama el curso va en el idioma del país: `"curso.etapa.chile.basica": "{0}º básico {1}"` (el número y la letra).
- Al nacer se eligen país, ciudad y comuna según los pesos, una madre y un padre con nombres del país, y el hijo lleva el primer apellido del padre y luego el de la madre.

### Mortalidad (campo `mortalidad` de country.json)

La probabilidad de morir de causas naturales sale de la **tabla de vida oficial** del país (en Chile, del INE). Cada fila es una edad y la probabilidad de morir durante ese año, por sexo:

```json
"mortalidad": [
  { "edad": 0, "femenino": 0.0072, "masculino": 0.00813 },
  { "edad": 5, "femenino": 0.00014, "masculino": 0.00016 },
  { "edad": 110, "femenino": 1, "masculino": 1 }
]
```

- Las edades van de menor a mayor; entre dos filas el núcleo interpola en línea recta y después de la última usa la última.
- Cada semana se tira el dado con la probabilidad semanal equivalente, para todos los personajes (también los padres).
- La salud cambia el riesgo: con salud 40 o más vale la tabla; por debajo sube en línea recta hasta 10 veces con salud 0.
- Si el país no tiene tabla, nadie muere de causas naturales (útil en pruebas).
- La salud se acerca sola a la "salud esperada" de la edad (85 hasta los 40, 40 a los 90), unos 4 puntos al año: el cuerpo se recupera de lo que restan los eventos y envejece aunque no pase nada.
- Al morir el jugador se escribe `diario.muerte`; al morir su madre, padre, pareja o un hijo, `diario.muerte_madre`, `diario.muerte_padre`, `diario.muerte_pareja`, `diario.muerte_hija` o `diario.muerte_hijo`. En todos los casos el tiempo se detiene. Quien muere deja de tener pareja.

#### Duelo (N14, `GriefSystem`)

Cuando muere alguien de la vida del jugador (cualquier persona con quien tiene relación: familia, pareja, amistad, ex, rival, jefe, colega o conocido), el núcleo le abre un **duelo** con el peso de lo que esa persona era para él:

- Madre, padre, pareja o un hijo: 60 + cariño × 0,4. Hermanos y abuelos: 30 + cariño × 0,5. Una amistad: cariño × 0,8. Una ex: cariño × 0,4. Los demás: cariño × 0,3. Con peso menor a 10 no hay duelo (alguien que casi no conocías).
- Dura de 8 semanas (peso bajo) a 52 (peso 100). La pena parte en el peso y baja pareja hasta 0; acompañarse la acorta (`persona.aliviar_duelo(n)`) y encerrarse la alarga.
- Mientras duele, la pena es un techo: la felicidad no pasa de 100 − pena × 0,6 y la energía de 100 − pena × 0,4. Con varios duelos manda el que más duele.
- Pasado un año y sin pena, el duelo se olvida (quien murió sigue en Tu gente como "falleció").
- Los momentos del duelo usan `"con": "fallecido"` y preguntan `persona.lazo`, `persona.peso_duelo` y `persona.semanas_desde_muerte` (paquete base: velorio, te enteras, cuando cuesta, al año; Chile agrega el funeral con su costo y la cuota mortuoria de la AFP, y el permiso por fallecimiento del Código del Trabajo).

| En el lenguaje | Qué es |
|---|---|
| `jugador.en_duelo`, `jugador.pena` | Si hoy le duele alguna muerte, y cuánto (la pena más alta, 0 a 100) |

### Leyes (campo `leyes` de country.json)

Cada país trae sus propias leyes. Los eventos preguntan por la ley, nunca por el país, así un mismo evento sirve para todos los países:

```json
"leyes": {
  "ley.edad_voto": 18,
  "ley.matrimonio_igualitario": true,
  "ley.aborto": "tres_causales"
}
```

- El id empieza con `ley.`; el valor es sí/no (`true`/`false`), un número (una edad, un monto) o un texto (una modalidad).
- En condiciones y efectos: `ley('ley.edad_voto')` da el valor en el país donde vive el jugador.
- `cambiar_ley('ley.matrimonio_igualitario', true)` cambia la ley del país del jugador durante la partida (solo efectos): por ejemplo, un evento histórico que la aprueba.
- **Todo país debe definir las leyes que usan los eventos.** Si un evento usa `ley('ley.x')` y algún país no la tiene, el validador lo avisa.
- Cada valor se anota con su fuente en el `SOURCES.md` del país.

### Economía (campo `economia` de country.json)

Cada país trae cómo funciona su dinero. El juego tiene su propio calendario, así que la inflación no se copia de años reales: **la genera el juego** con los datos del país, y sigue avanzando generación tras generación.

```json
"economia": {
  "inflacion": {
    "regimen_inicial": "economia.inflacion.estable",
    "indice_inicial": 0.41,
    "regimenes": [
      { "id": "economia.inflacion.estable", "anual_min": 0.02, "anual_max": 0.04, "variacion_mensual": 0.003,
        "cambio_anual": { "economia.inflacion.alta": 0.08 } },
      { "id": "economia.inflacion.alta", "anual_min": 0.06, "anual_max": 0.13, "variacion_mensual": 0.006,
        "cambio_anual": { "economia.inflacion.estable": 0.55 } }
    ]
  }
}
```

- Un **régimen** es un "clima" de la economía: estable, alta, hiperinflación… Su id empieza con `economia.inflacion.`.
- `anual_min` y `anual_max`: rango de la inflación anual (0.03 = 3 %). Al entrar al régimen sale un valor al azar en ese rango, y cada mes se mueve hasta `variacion_mensual` hacia arriba o abajo, sin salirse del rango.
- `cambio_anual`: probabilidad al año de pasar a otro régimen. 0.08 es, en promedio, un episodio cada 12 años; 0.55 es que dura cerca de un año y medio. A un régimen que no aparece en ningún `cambio_anual` solo se llega con un evento (`cambiar_inflacion`).
- El año tiene 12 meses (de 4 o 5 semanas). Al empezar cada mes suben los precios y se tiran los dados de cambio de régimen.
- Cuando el país del jugador cambia de régimen, se escribe en su diario `diario.<id del régimen>` (por ejemplo `diario.economia.inflacion.alta`). Ese texto es obligatorio.
- **Montos en los paquetes ("dinero de los paquetes"):** se escriben con los precios reales de hoy, y `precio(monto)` los lleva a los precios del momento de la partida (multiplicando por el índice de precios). Así un evento escrito una vez sirve en cualquier generación.
- `indice_inicial` (opcional, mayor que 0 y hasta 1): el índice de precios cuando nace el jugador. Con la inflación del país, el índice vuelve a 1 (los precios de hoy) cerca de los 25 años, cuando el jugador empieza a pagar sus cosas: así lo que paga de adulto se parece a lo que cuesta hoy, y de niño las cosas costaban menos, como en la vida real. Se calcula como 1 dividido por cuánto suben los precios en 25 años (en Chile, con cerca de 3,6 % al año, 2,45 veces: 0,41). Si falta, 1.
- `quitar_ceros` (opcional): el país le quita ceros a su moneda cuando los precios crecen demasiado, como Argentina en 1970, 1983, 1985 y 1992. `ceros` es cuántos se quitan cada vez (3 = 1.000 viejos son 1 nuevo), `al_llegar` cuántas veces los precios de hoy tienen que costar las cosas, en la moneda del momento, y `diario` la línea que lee el jugador. Por dentro los montos no cambian: los ceros se quitan al escribirlos (`Economy.CurrencyRules`, usado por `MoneyLabel`), así que nadie gana ni pierde y no hay nada nuevo que guardar.
- Si falta el campo, los precios nunca cambian (útil en pruebas).

#### Sueldos y liquidación (`economia.sueldos` y `economia.liquidacion`)

```json
"sueldos": { "minimo": 539000, "tipico": 760000, "relativo_sin_titulo": 0.85, "reajuste_meses": 12 },
"liquidacion": {
  "dependiente": [
    { "id": "descuento.chile.afp", "tasa": 0.1115, "tope": 3500000, "rebaja_impuesto": true }
  ],
  "honorarios": [ { "id": "descuento.chile.retencion_honorarios", "tasa": 0.1525 } ],
  "impuesto_mensual": [ { "desde": 0, "tasa": 0 }, { "desde": 931500, "tasa": 0.04 } ]
}
```

- Todos los montos son **mensuales, brutos y en dinero de los paquetes**. El núcleo los lleva a precios de hoy con el índice de precios (como hacen la UF y la UTM en Chile).
- `minimo` y `tipico` (la mediana): sueldos de referencia del país. `relativo_sin_titulo`: cuánto gana alguien sin título frente al típico.

**Ingresos del país** (`economia.ingresos_del_pais`, opcional, D15-3h4): cuánto gana de verdad la gente que trabaja en el país, por tramos, según la encuesta oficial. Con esto la liquidación dice "Ganas más que 6 de cada 10 trabajadores". Si falta, la liquidación no te compara.

```json
"ingresos_del_pais": {
  "fuente": "fuente.chile.esi",
  "tramos": [ { "hasta": 100000, "porcentaje": 4.7 }, { "hasta": 200000, "porcentaje": 4.3 }, { "porcentaje": 4.3 } ]
}
```

- `fuente`: clave de texto con el nombre de la encuesta y su año ("Encuesta Suplementaria de Ingresos 2025, INE").
- `tramos`: del más bajo al más alto. Cada uno va desde el `hasta` del anterior (el primero desde 0) hasta su `hasta` (sin incluirlo), en ingreso **líquido** al mes de la ocupación principal y en dinero de los paquetes; el último va sin `hasta`. `porcentaje`: qué parte de los que trabajan está ahí. Tienen que sumar 100 (entre 99,5 y 100,5 por el redondeo de la fuente). Dentro de un tramo se reparte parejo; sobre el último no se inventa nada (cuenta solo a los de abajo).
- `reajuste_meses`: cada cuánto se reajustan los sueldos según la inflación. Entre reajustes el sueldo pierde poder de compra (con inflación alta se nota mucho, como en Argentina).
- `dependiente` y `honorarios`: descuentos de la liquidación según el tipo de trabajo. Cada uno con `id` (empieza con `descuento.`, y es la clave de su nombre en `lang/`), `tasa`, `tope` opcional (el tope imponible) y `rebaja_impuesto` (si se resta antes de calcular el impuesto).
- `impuesto_mensual`: tramos del impuesto que se descuenta cada mes a quien tiene contrato. Cada parte del sueldo paga la tasa de su tramo. Su nombre en la liquidación es el texto `descuento.impuesto_mensual`.
- Al empezar cada mes, quien tiene trabajo recibe el **líquido** (bruto menos descuentos) en su dinero, y queda guardada su liquidación.
- Si un evento usa `sueldo_minimo()`, `sueldo_tipico()` o `sueldo_titulo()`, todo país debe tener `sueldos`.

**Cuántas vidas logran cada sello** (`sellos`, al primer nivel de country.json, opcional, D15-6f): lo que pasa **en el juego**, no en la vida real. Con esto cada sello del expediente cerrado dice "Lo logran 8 de cada 10 vidas" o "Lo logra 1 de cada 12 vidas". Si falta, los sellos no lo dicen.

```json
"sellos": { "vidas": 400, "logran": { "pareja": 0.470, "casa": 0.200 } }
```

- `vidas`: cuántas vidas jugó el simulador para medirlo. `logran`: por id de sello (`pareja`, `hijos`, `nietos`, `titulo`, `casa`, `sin_deudas`, `jubilo`, `ochenta`), qué parte de las vidas lo logra, de 0 a 1.
- Se mide con `dotnet run -c Release --project tools/MistakesLife.Simulator -- 400 105 --pais pais.x` (vidas hasta el final): la sección "Sellos" del informe trae la línea lista para copiar. Se vuelve a medir cuando el contenido cambia mucho.

#### Gastos del mes (`economia.gastos`)

```json
"gastos": {
  "edad_desde": 18,
  "felicidad_en_rojo": 1,
  "deuda_por_deficit": "deuda.chile.linea_credito",
  "recargo_atraso": 0.03,
  "categorias": [
    { "id": "gasto.chile.cuentas", "monto": "100000", "condiciones": "jugador.tiene('vive_independiente') && !jugador.cuentas_incluidas", "compartido": true },
    { "id": "gasto.chile.aporte_casa", "monto": "jugador.sueldo_liquido * 0.1", "a_precios_de_hoy": true, "condiciones": "jugador.tiene('aporta_decimo')" }
  ]
}
```

- Al empezar cada mes, después del sueldo, el jugador paga cada gasto cuyas `condiciones` se cumplan (desde `edad_desde`; antes los pagan sus padres). Por ahora solo el jugador lleva sus cuentas.
- `monto` es una **expresión** del lenguaje que da el monto mensual en dinero de los paquetes: un número (`"100000"`), una cuenta (`"160000 + 80000 * jugador.hijos_menores"`) o una función como `arriendo('vivienda.pieza')`. El arriendo y la comida **no** son gastos: salen del contrato que firmó el jugador (ver Vivienda) y de la compra que eligió (ver Supermercado).
- `compartido`: se divide en dos si tiene pareja.
- `a_precios_de_hoy` (opcional): el `monto` ya viene en dinero de hoy y no se reajusta otra vez (por ejemplo `"causa('causa.chile.alimentos_demandado').monto"`, que ya se reajusta solo).
- `ingreso` (opcional): es plata que el jugador **recibe** cada mes en vez de pagarla (la pensión de alimentos que le paga el otro papá). Suma al dinero, queda en la cartola del mes con monto negativo (Tu dinero la muestra como plata que entró) y no cuenta en `jugador.gastos`.
- El `id` empieza con `gasto.` y es la clave de su nombre en `lang/`.
- Cada mes en que los gastos son más que el dinero suma uno a `jugador.meses_en_rojo` y resta `felicidad_en_rojo` (estrés financiero). Al alcanzar de nuevo, vuelve a 0.
- Cada mes que empieza con la felicidad bajo 35 suma uno a `jugador.meses_triste`; al volver a 35 o más, vuelve a 0 (D8-4, 22-12-2026). La depresión lo usa en sus causas (`causa.tristeza` con 3 meses, `causa.tristeza_larga` con 6) y el momento `evento.chile.salud.animo_bajo` avisa desde los 2 meses, antes del diagnóstico.
- Lo mismo con la salud (B3, 27-12-2026): cada mes que empieza con la salud bajo 40 suma uno a `jugador.meses_salud_baja`. Con 3 meses es la causa `causa.salud_baja` de las enfermedades que van y vienen.
- El chequeo del año (B3): `jugador.hacer_chequeo()` lo anota (y le pone nombre a lo que dejaba pasar) y `jugador.semanas_desde_chequeo` dice cuánto hace (9999 si nunca). `jugador.familia_con_cancer` es si su mamá o su papá lo tuvo (marca `tuvo_cancer`). Un momento a pedido con un `texto` que empieza con `accion.cuidarte.` sale como botón en Salud, en "Cuidarte". Fumar es la marca `fuma`.
- `deuda_por_deficit` (opcional): la deuda de `economia.deudas` que cubre lo que falta, como la línea de crédito del banco. El dinero queda en 0 y lo que faltó pasa a esa deuda, con su interés (diario `diario.gastos.linea_credito` la primera vez). En un país con `economia.bancos`, como en la vida real, la línea solo la trae la cuenta del banco que tiene `linea_veces_sueldo` (la cuenta corriente), con un cupo de su último sueldo líquido por esas veces (`CreditLineRules`, D6-2d). En un país sin bancos la tiene cualquiera, y `cupo_deficit` (en dinero de los paquetes) es hasta cuánto llega. Si la línea castigada se cierra, ya no cubre.
- `recargo_atraso` (opcional, D6-2d): lo que no cubre una línea (no la tiene, se le acabó el cupo o se la cerraron) queda como cuentas atrasadas (`Character.UnpaidBills`, diario `diario.gastos.cuentas_atrasadas` la primera vez) que se pagan al empezar el mes siguiente con ese recargo (0,03 = 3 %), en la línea `gasto.cuentas_atrasadas`. Sin él, lo que falta no se paga. Sin `deuda_por_deficit` ni `recargo_atraso`, el dinero queda en negativo.

#### Vivienda (`economia.vivienda`)

Nada se cobra si el jugador no lo eligió: el arriendo sale de un **contrato** que firma en un evento (`jugador.arrendar('vivienda.pieza')`), con el precio de su comuna ese día.

```json
"vivienda": { "plazo_meses": 12, "garantia_meses": 1, "reajuste_meses": 6, "tipos": [
  { "id": "vivienda.pieza", "incluye_cuentas": true },
  { "id": "vivienda.departamento" },
  { "id": "vivienda.casa" }
] }
```

y en cada comuna, el arriendo típico de cada tipo (en dinero de los paquetes):

```json
{ "id": "comuna.puente_alto", "arriendos": { "vivienda.pieza": 250000, "vivienda.departamento": 420000, "vivienda.casa": 650000 } }
```

- Al firmar deja `garantia_meses` de arriendo de garantía (se devuelve al dejar el arriendo o al cambiarse) y queda con la marca `vive_independiente`.
- Cada mes paga el arriendo del contrato (la mitad si tiene pareja), como primera línea de sus gastos, con el id del tipo (`vivienda.pieza`, que es también su clave en `lang/`).
- El arriendo no cambia entre reajustes: cada `reajuste_meses` sube con la inflación del país.
- El contrato dura `plazo_meses`; en 0 sigue mes a mes hasta que el jugador lo renueve o lo deje (el evento `evento.fin_contrato_arriendo` le pregunta).
- `incluye_cuentas`: el arriendo ya trae luz, agua e internet (`jugador.cuentas_incluidas`), como casi siempre en una pieza.
- Toda comuna del país debe tener el precio de cada tipo **genérico** (sin `clase`), y todo tipo que use un evento debe existir en todo país.

**Buscar dónde vivir por aviso (D7a).** Además de las genéricas, cada país trae sus viviendas con aviso: las que tienen `clase` (`baja`, `media` o `alta`), con su `forma` (la genérica a la que se parecen: la usan la escena y `jugador.vivienda_forma`), `m2`, `dormitorios`, `banos` (0: baño compartido), `pisos_edificio` (en deptos; el aviso cae en uno) y `detalles` (claves de texto del aviso):

```json
{ "id": "vivienda.depto_dos_dormitorios", "forma": "vivienda.departamento", "clase": "media", "m2": 55, "dormitorios": 2, "banos": 1, "pisos_edificio": 15, "detalles": ["detalle.con_ascensor"] }
```

Las comunas del mapa de Dónde vives tienen `clase`, el viaje a la pega (`traslado_minutos`, `traslado_como` con su clave de texto y `tardes_traslado`: tiempos libres al mes que se lleva el viaje, solo para quien trabaja o estudia una carrera), los arriendos de sus viviendas con aviso (solo las de su misma clase) y `gastos_comunes` por tipo. `peso_nacimiento` 0 deja una comuna en el mapa sin que nadie nazca ahí todavía.

```json
{ "id": "comuna.maipu", "peso_nacimiento": 0, "clase": "media", "traslado_minutos": 50, "tardes_traslado": 1, "traslado_como": "traslado.chile.metro_l5",
  "arriendos": { "vivienda.pieza": 280000, "vivienda.departamento": 450000, "vivienda.casa": 650000, "vivienda.depto_dos_dormitorios": 450000 },
  "gastos_comunes": { "vivienda.depto_dos_dormitorios": 60000 } }
```

La `ficha` de una comuna (D7a-5b) trae datos reales para la pantalla "Cómo es vivir aquí", cada uno con su año (si falta el año, el paquete no carga): `denuncias_100mil` y `denuncias_ano` (denuncias de delitos de mayor connotación social por 100 mil habitantes), `colegios_publicos`, `colegios_subvencionados`, `colegios_pagados` y `colegios_ano`, `consultorios` y `consultorios_ano`. Todo es opcional: lo que no se sabe no se muestra. Las fuentes van en el SOURCES.md del país.

```json
"ficha": { "denuncias_100mil": 1611.9, "denuncias_ano": 2023, "colegios_publicos": 28, "colegios_subvencionados": 160, "colegios_pagados": 8, "colegios_ano": 2024, "consultorios": 10, "consultorios_ano": 2024 }
```

La `calle` de una comuna (D7a-5d) dice cómo se ve su calle en la escena del barrio; al mudarte cambia. Son ids de modelos 3D (los de `tools/blender/modelos/`), que la pantalla pone en fila según lo que mide cada uno: `casas` (tu vereda, de izquierda a derecha: `barrio.casa_humilde`, `barrio.casa_media`, `barrio.casa_acomodada` o una vivienda de los avisos como `vivienda.depto_block`), `tu_casa` (cuál de ellas es la tuya, contando desde 0; si arriendas una vivienda con aviso, ahí va la que arrendaste), `al_frente` (lo que hay después del colegio: `barrio.almacen`, `barrio.plaza`, `barrio.feria`, `barrio.metro`, `barrio.supermercado`, `barrio.mall`; en Buenos Aires `barrio.kiosco`, `barrio.subte_a`, `barrio.subte_d` y `barrio.estacion_roca`), `arboles` (0 a 5) y `ciclovia`. La fila de casas se llena hasta unos 44 metros: con edificios caben menos. Sin `calle` se dibuja la calle de siempre, con casas según el nivel del hogar.

```json
"calle": { "casas": ["vivienda.casa_pareada", "barrio.casa_media", "vivienda.depto_dos_dormitorios"], "tu_casa": 1, "al_frente": ["barrio.supermercado", "barrio.plaza"], "arboles": 3, "ciclovia": true }
```

La `comision_corredora` de una comuna (D7a-6a, opcional) reemplaza la del país (`economia.vivienda.arrendar.comision_corredora`) cuando la ley del lugar es distinta: en la Ciudad de Buenos Aires el inquilino no paga comisión (Ley 5859), así que Caballito y Palermo llevan `"comision_corredora": 0`; en el conurbano se usa la del país. Es parte de un mes de alquiler (1 = un mes) y no puede ser negativa.

La `casa_familia` de una comuna (D7a-5f) dice en qué vivienda vive una familia de ahí según el nivel de su hogar: la primera cuyo `hasta_nivel` (0 a 100) alcanza, o la última si el nivel es más alto. Mientras el jugador vive con su familia, esa vivienda es su casa por dentro (su interior de Blender, `interior.<nombre>`) y su casa en la calle. Van de menor a mayor nivel y solo con viviendas de `economia.vivienda.tipos` del país. Sin `casa_familia` se ve la pieza de siempre.

```json
"casa_familia": [{"hasta_nivel": 30, "vivienda": "vivienda.depto_block"}, {"hasta_nivel": 50, "vivienda": "vivienda.casa_villa"}, {"hasta_nivel": 100, "vivienda": "vivienda.casa_pareada"}]
```

Lo que piden para arrendar va en `economia.vivienda.arrendar`:

```json
"arrendar": { "renta_veces": 3, "renta_veces_dueno": 2, "meses_trabajo": 3, "meses_adelantado": 1, "comision_corredora": 0.5, "impuesto_comision": 0.19,
  "avisos_corredora": 0.6, "avisos_por_vivienda": 3, "variacion_precio": 0.1, "carino_aval": 60, "ingreso_hogar_deciles": [93302, 434724, 637158, 836204, 1035180, 1253610, 1371133, 1765693, 2436333, 4717868] }
```

- Cada mes hay `avisos_por_vivienda` avisos de cada vivienda en cada comuna que tiene su precio, con el arriendo hasta `variacion_precio` más arriba o más abajo del típico (de a $5.000), de corredora (`avisos_corredora` de cada uno) o del dueño. Salen siempre iguales de la semilla de la partida y del mes (`Economy.ListingRules`).
- La corredora pide contrato (o boletas) con `meses_trabajo` en la pega, ganar en líquido `renta_veces` el arriendo y no estar en DICOM, y cobra `comision_corredora` de un mes más `impuesto_comision`. El dueño directo pide ganar `renta_veces_dueno` el arriendo, con cualquier trabajo, y no revisa DICOM.
- Al firmar se paga la garantía, `meses_adelantado` (esos meses no se vuelve a cobrar el arriendo) y la comisión. Si te vas antes de que termine el contrato anterior, pierdes su garantía.
- El aval (mamá o papá con `carino_aval` de cariño hacia ti, sin DICOM) reemplaza tus papeles y tu sueldo por lo que gana su hogar: el promedio del decil de su nivel del hogar en `ingreso_hogar_deciles`.
- Los gastos comunes se cobran cada mes aparte del arriendo (`gasto.gastos_comunes`), divididos como el arriendo.

**Comprar casa (D7b).** Cómo se compra en el país va en `economia.vivienda.comprar`, y el precio de venta típico de cada vivienda con aviso, en `ventas` de cada comuna (en la `unidad` del país: UF en Chile). Solo llevan precio de venta las viviendas que se arriendan en esa comuna; la pieza no se vende.

```json
"comprar": { "app": "app.mi_techo", "unidad": "moneda.uf", "valor_unidad": 41340, "pie_minimo": 0.2, "tasa_anual": 0.041, "plazos_anos": [15, 20, 25, 30], "plazo_aviso": 25,
  "maximo_dividendo_sueldo": 0.25, "meses_trabajo": 12, "seguros_mes": 0.0004, "gastos_compra": 0.025, "avisos_por_vivienda": 2, "variacion_precio": 0.08, "edad_app": 18,
  "semanas_visita": 1, "rebaja_oferta": 0.05, "semanas_respuesta_oferta": 2, "acepta_oferta": 0.4, "acepta_por_sobreprecio": 3,
  "bancos": [ { "banco": "banco.chile.pacifico", "tasa_anual": 0.040, "puntaje_minimo": 550, "pide_contrato": true, "semanas_respuesta": 2 } ],
  "ayuda_pie": { "a_quien": ["madre", "padre"], "partes": [1, 0.5, 0.25], "sueldos_trabaja": 4, "sueldos_jubilado": 4, "carino_minimo": 50, "carino_todo": 75, "semanas_respuesta": 1, "meta": "meta.pie_casa" } }
"ventas": {"vivienda.depto_dos_dormitorios": 2370, "vivienda.casa_pareada": 3230, "vivienda.casa_patio": 4300}
```

- `app` es la app de casas del celular (el nombre cambia por país en las tablas de idioma: "Mi Techo" en Chile, "Mudate" en la variante `es-AR`). Aparece desde `edad_app` con celular. `marca` (opcional, `mitecho` si falta) dice sus colores en Unity: `mitecho` terracota sobre oscuro cálido, `mudate` celeste porteño sobre tinta (D7b-1d-2).
- En Argentina (D7b-1d-2) la `unidad` es el dólar (`moneda.dolar`, "US$ {0}") y `valor_unidad` el dólar oficial de hoy en pesos; como decidió Isaias, el dólar del juego sube con la inflación del juego igual que la UF. `bancos` puede faltar: sin bancos que den crédito para casas, "¿Cómo la pagás?" solo ofrece pagar al contado (hasta el crédito UVA, D7b-1d-3). Una comuna sin `ventas` (Florencio Varela, sin precio con fuente) no aparece en la app. Los momentos de la visita son del paquete del país (`evento.argentina.casa.visita`, con y sin pareja).
- `valor_unidad` es lo que vale una unidad hoy en dinero de los paquetes (la UF de noviembre de 2026); sube con el índice de precios, como la UF: el precio en UF de un aviso se queda y el de pesos sube. `unidad` es la clave de texto con que se escribe ("UF {0}").
- Cada mes hay `avisos_por_vivienda` avisos de venta de cada vivienda en cada comuna con `ventas`, con el precio hasta `variacion_precio` más arriba o más abajo (de a 10 unidades). Salen siempre iguales de la semilla y del mes (`Economy.PurchaseRules`).
- Lo que pagarías al mes: se presta el precio menos el pie (desde `pie_minimo`), con cuota fija a `tasa_anual` (dividida en 12) y el plazo en años (`plazos_anos`; el aviso usa `plazo_aviso`), más `seguros_mes` de lo prestado. Los bancos piden tener el pie (la plata de la cuenta y las metas de ahorro), que el dividendo no pase de `maximo_dividendo_sueldo` del sueldo líquido y `meses_trabajo` en un trabajo con contrato. `gastos_compra` es lo que cuesta la notaría, el Conservador, la tasación y el estudio de títulos, como parte del precio.
- Ir a ver la casa (D7b-1b, `Economy.HomeVisitRules`): desde un aviso se pide una visita (gasta una tarde libre); queda para dentro de `semanas_visita`. La muestra un corredor de esa comuna (rol `corredor`, una persona con nombre que nace la primera vez y es la misma para las casas de esa comuna), que escribe por Mensajito para confirmarla (`diario.casa.visita_agendada`). La semana de la visita pasa el momento con `"fecha": "visita_casa"`, `"con": "corredor"` y `"lugar": "lugar.visita_casa"` (la escena es la casa del aviso por dentro, vacía, contigo, tu pareja y el corredor). Sus opciones llaman a `jugador.elegir_casa()`, `jugador.ofrecer_casa()`, `jugador.pensar_casa()` o `jugador.seguir_buscando_casa()`; lo pensado se decide después en la app. Una casa a la vez; si la visita no alcanza a pasar en tres semanas, se pierde.
- ¿Cómo la pagas? (D7b-1c, `Economy.MortgageRules`): con la casa elegida, al contado si la plata de la cuenta y los ahorros alcanzan para el precio más `gastos_compra`, o con crédito: se elige el pie (desde `pie_minimo`) y los años (`plazos_anos`) y se pide la preaprobación a los `bancos` (los de `economia.bancos` que dan hipotecario, cada uno con su `tasa_anual`). Cada banco contesta en 1 a `semanas_respuesta` semanas y revisa, en orden: deudas atrasadas o DICOM (`deudas`), trabajo con contrato (`contrato`; con `pide_contrato`, tampoco boletas), `meses_trabajo` (`antiguedad`), su `puntaje_minimo` (`puntaje`), el pie (`pie`) y que el dividendo no pase de `maximo_dividendo_sueldo` (`renta`). Lo que contesta se anota como `diario.casa.banco.<banco>.<aprobado o motivo>` y llega su correo (`mail/casa_propia.json`). Si aprueba, pasa el momento con `"fecha": "preaprobacion_casa"` en tu casa, que llama a `jugador.aceptar_credito_casa()` (sigue con el de menor tasa) o `jugador.ver_respuesta_banco()`; `jugador.creditos_casa_aprobados` y `jugador.bancos_casa_esperando` dicen cuántos aprobaron y cuántos faltan. Lo que sigue (papeles, notaría) es D7b-2. Un banco puede cobrar menos según quién pide (D7b-1d-3, `MortgageRules.RateOf`): `"tasa_con_sueldo"` vale si te pagan el sueldo ahí (trabajo con contrato y tu cuenta en ese banco) y `"tasa_en_comunas"` con su lista `"comunas"` vale si la vivienda queda en una de ellas; se cobra la más baja que te toque. Con `"cuota_despues_anos": 5` en `comprar`, cada banco muestra además la cuota de hoy y la del año 6 si los precios siguen subiendo como en los últimos 12 meses (para créditos que se ajustan por inflación con inflación alta, como el UVA de Argentina). Con `"suma_pareja"` (D7b-1d-4, `Economy.PartnerLoanRules`), quien vive con su pareja y ella o él tiene un ingreso puede pedirle que firme el crédito: la pareja contesta en `semanas_respuesta` semanas por Mensajito (`diario.casa.suma_pareja` si acepta, `diario.casa.pareja_no` si no) y acepta si su cariño llega a `carino_minimo` y su confianza a `confianza_minima`; si dice que no, se vuelve a preguntar después de `semanas_volver_a_preguntar`. Firmando juntos, el banco suma su sueldo y la revisa como al jugador (deudas, contrato, `meses_trabajo`); si algo falla contesta `pareja`. Donde el país pide sueldos mínimos (en la unidad de `comprar`): con matrimonio o unión civil, `renta_pareja_con_union` para la pareja; sin unión, `renta_titular_sin_union` para el jugador y `renta_conjunta_sin_union` para los dos.
- Los papeles de la casa (D7b-2a-1, `Economy.PaperworkRules`, con `tramites` en `comprar`): al aceptar el crédito o pagar al contado empieza `HomePaperwork`. (1) Promesa: en `semanas_promesa` semanas pasa el momento con `"fecha": "tramite_casa"` en `lugar.notaria` con el corredor; `jugador.firmar_promesa()` deja la `garantia` (parte del precio, `movimiento.garantia_promesa`) y fija la firma de la escritura en `semanas_firmar` semanas (`semanas_firmar_largo` con la cláusula `plazo`). `jugador.pedir_clausula('devolucion')` o `('plazo')` pide una cláusula: los dueños contestan en `semanas_respuesta` y aceptan con probabilidad `acepta_clausula`; si no, vuelve el momento (`clausula_no`). (2) Tasación (solo con crédito): en `semanas_tasacion` semanas llega el correo `diario.casa.tasacion.<banco>.ok|baja`; sale baja con probabilidad `tasacion_baja` (`tasacion_baja_negociada` si ofreciste menos), entre `baja_minima` y `baja_maxima` bajo el precio. Ahí `jugador.pedir_rebaja_casa()` (aceptan con `acepta_rebaja`), `jugador.seguir_con_tasacion()` (pones la diferencia) o `jugador.echarse_atras_casa()`. (3) Títulos: en `semanas_titulos` semanas; en casas (`vivienda.casa`) sale un problema con probabilidad `problema_titulos` (ampliación sin recepción final o herencia sin posesión efectiva, mitad y mitad): `jugador.esperar_titulos()` (los dueños lo arreglan en `semanas_arreglo`), `jugador.seguir_igual_casa()` (con crédito, el banco presta sobre `valor_sin_ampliacion` de la tasación) o echarse atrás. Echarse atrás devuelve la garantía si no se firmó la promesa, si la cláusula de devolución cubre la tasación baja o si el problema es de los dueños; si no, se pierde. Si una decisión espera más de 3 semanas, se toma sola. La preaprobación vale `vigencia_preaprobacion` semanas. Condiciones: `jugador.tramite_casa` (`promesa`, `clausula_no`, `tasacion_baja`, `titulos`), `jugador.puede_firmar_promesa`, `jugador.puede_pedir_clausula`, `jugador.puede_pedir_rebaja_casa`, `jugador.puede_seguir_igual_casa`, `jugador.casa_con_credito`, `jugador.problema_titulos`. Al terminar queda en `ReadyToSign`.
- La firma de la casa (D7b-2a-2, `Economy.SigningRules`, en `tramites`): con los papeles listos, la notaría da el día de la firma en `semanas_firma` semanas (a más tardar la fecha de la promesa; si los papeles se atrasaron sin culpa del comprador, la promesa se alarga hasta ese día). Ese día pasa el momento con `"fecha": "tramite_casa"` y `jugador.tramite_casa == 'firma'`. Se necesita el pie que falta (el pie menos la garantía; al contado, el precio menos la garantía) y cada uno de los `gastos`: `{ "id", "unidades", "parte_precio", "parte_credito", "tope", "solo_credito" }` (monto fijo en la unidad del país, parte del precio, parte del crédito, tope en pesos y si solo se cobra con crédito); su texto es `ui.tramites.gasto.<id>`. Cuenta la plata de la cuenta y la de la meta del pie si se puede sacar ya. El crédito es sobre el menor valor entre el precio y la tasación. `jugador.puede_firmar_escritura` y `jugador.firmar_escritura()` (paga el pie con `movimiento.pie_casa` y cada gasto con `movimiento.gasto_casa` y su nombre); `jugador.puede_correr_firma` y `jugador.correr_firma()` (la corre `semanas_correr_firma` sin pasarse de la promesa). El corredor avisa `aviso_semanas` antes de que venza la promesa (`diario.casa.promesa_por_vencer`); si vence con los papeles listos y sin firmar, pierdes la garantía. Después de firmar no se puede echar atrás; en `semanas_inscripcion` semanas llega el INSCRITO (`diario.casa.inscrita`) y la compra queda `Registered`.
- Las llaves y la mudanza (D7b-2a-3, `Economy.HomeKeysRules`, en `tramites`): al firmar con crédito nace la deuda `deuda_hipotecaria` (en `economia.deudas`; una deuda puede tener tasa propia, la del banco, y el tipo puede llevar `tasa_nominal`, la anual dividida en 12, y `seguros_mes`, una parte de lo que se debe que se paga con la cuota sin bajarla). Con el INSCRITO, en `semanas_llaves` semanas pasa el momento con `jugador.tramite_casa == 'llaves'`: `jugador.mudarse_a_tu_casa()` (si arriendas, paga los meses de aviso que faltan con `movimiento.aviso_arriendo` y le devuelven la garantía) o `jugador.esperar_aviso_arriendo()` (avisa hoy si no había avisado y se muda solo cuando se cumple el aviso). `aviso_arriendo_meses` es el aviso que pide el contrato; `jugador.avisar_arriendo()` lo da (después de firmar la promesa). Condiciones: `jugador.casa_propia` (vive en su casa), `jugador.tiene_casa_propia`, `jugador.puede_avisar_arriendo`, `jugador.puede_esperar_aviso`. `jugador.vivienda` sigue siendo solo lo que arriendas.
- Los papeles en otro país (D7b-2b, en `tramites`): `garantia_unidades` fija la garantía (la reserva) en unidades del país en vez de una parte del precio; `problemas_titulos_tipos` dice qué problemas puede encontrar el estudio de títulos (por defecto "ampliacion" y "posesion_efectiva"; Argentina usa "inhibicion", que nunca deja seguir igual) y `problemas_solo_casas` (por defecto `true`) si solo las casas los tienen. `multa_rescision` reemplaza los meses de aviso del arriendo (`aviso_arriendo_meses` 0): al mudarte pagas esa parte de los meses que faltan del contrato (`movimiento.rescision_alquiler`). `semanas_inscripcion` y `semanas_llaves` en `[0]` dan la posesión el día de la escritura. Cada gasto de `gastos` puede llevar `exento_hasta` (un precio en pesos de los paquetes que sube con los precios: se cobra solo sobre lo que lo pasa) y `comunas` (solo se cobra en esas). Las listas de semanas del paquete reemplazan las de fábrica.
- El vecino y el certificado de dominio (D7b-2a-4, en `tramites`): cada aviso esconde algo según `secretos_casa` ("humedad", "ruido", "deuda_gastos_comunes" o nada), siempre igual para el mismo aviso. En la visita, `jugador.preguntar_vecino()` (si `jugador.puede_preguntar_vecino`: gasta una tarde) agenda la vuelta al barrio la semana siguiente: un momento con `"fecha": "visita_casa"`, `"con": "vecino_casa"` y `jugador.visita_vecino`; `jugador.vecino_conto` dice qué contó. Al mudarse, la humedad cobra `arreglo_humedad` UF (`movimiento.arreglo_humedad`) y el ruido quita `ruido_felicidad`; en las llaves se cobra la deuda de gastos comunes (`meses_deuda_gastos_comunes`, `movimiento.deuda_gastos_comunes`) si no le preguntaste al vecino. En la promesa, `jugador.revisar_dominio()` (si `jugador.puede_revisar_dominio`) paga `certificado_dominio` UF y la promesa vuelve la semana siguiente con `jugador.dominio_casa` ("pedido", "ok" o "no_calza"); `jugador.denunciar_falso_dueno()` deja la casa sin perder nada. Con probabilidad `falso_dueno` quien vende no es el dueño: si no revisaste, el estudio de títulos lo descubre y la garantía se pierde. `jugador.puede_ofrecer_casa` dice si todavía puedes ofrecer menos.
- Si no alcanza el pie (D7b-1c2, `Economy.DownPaymentHelpRules`, con `ayuda_pie`): "¿Cómo la pagas?" dice cuánto falta y ofrece dos salidas. (1) Pedirle a tu familia (`a_quien`: `madre`, `padre`, los vivos): tú eliges cuánto, una de las `partes` de lo que falta (todo, la mitad, un cuarto). Contesta en `semanas_respuesta` semanas: te lo da entero si le alcanza, o te dice que no. Si te quiere menos de `carino_minimo`, no; si no, le alcanza hasta `sueldos_trabaja` sueldos líquidos suyos (si está jubilado, `sueldos_jubilado` sueldos medianos del país; sin pega, nada), la mitad si te quiere menos de `carino_todo`. Ese tope es una estimación sin fuente (decisión de Isaias del 01-12-2026). La plata llega a tu saldo (`movimiento.ayuda_pie`), se anota `diario.casa.ayuda_pie.<rol>.<si o no>` y te escribe por Mensajito (`chats/ayuda_pie.json` del país). Si dijo que no, le puedes pedir otra vez, menos; si te ayudó, no se le pide más por esa casa. (2) Abrir la meta de ahorro `meta` por lo que falta (necesita cuenta), con los meses que tomaría apartando lo más que deja `apartar` del sueldo; lo ahorrado cuenta para el pie.
- Ofrecer menos: se ofrece `rebaja_oferta` bajo el precio publicado (de a 10 unidades), una vez por casa. El dueño contesta en 1 a `semanas_respuesta_oferta` semanas por el corredor (`diario.casa.oferta_aceptada` o `diario.casa.oferta_rechazada`, con su Mensajito). Acepta con probabilidad `acepta_oferta` si pide el precio típico de la comuna, más `acepta_por_sobreprecio` por cada vez el típico que pide de más (y menos si pide barato), entre 5 % y 95 %. Si acepta, la casa queda elegida a ese precio; si no, puedes quedártela al precio del aviso o seguir buscando.
- Tu casa (D7b-3a, `Economy.HomeValueRules`, con `"valor_casa": { "alza_anual": 0.029, "variacion_anual": 0.03, "rango": 0.05 }` en `comprar`): cuando la casa es tuya (`jugador.casa_propia`), "Dónde vives" muestra la sección Casa. Lo que vale hoy es el precio que pagaste (en la unidad del país) por el alza de cada año del juego desde las llaves; cada año sube `alza_anual` (el índice real de precios de vivienda del país) más o menos hasta `variacion_anual`, igual para todas las casas del país (sale de la semilla de la partida y del año, no se guarda). Se muestra redondeado de a 10 y como un rango de `rango` más o menos. Lo tuyo es lo que vale menos lo que debes del crédito hipotecario.
- Los impuestos de la casa (D7b-3a, `Economy.PropertyTaxRules`, con `"impuestos_casa"` en `comprar`): una lista; vale el primero cuyas `comunas` tienen tu casa, o el que no trae `comunas`. Cada uno: `id` (también es la línea del gasto y de la cartola, con su texto), `parte_avaluo` (el avalúo o la valuación fiscal como parte del valor de mercado), `exento` (lo que no paga, en pesos del año base, se reajusta con el índice de precios), `tramos` (lista de `{ "hasta": monto, "tasa": 0.00893 }` sobre lo afecto; el último sin `hasta`), `meses` (en qué meses se cobra; cada uno paga su parte del año), `exento_desde_edad` (la casa donde vives no paga desde esa edad: Chile, Ley 21.850) y `exento_jubilado` (no paga quien tiene pensión y vive en su casa: ABL de la Ciudad de Buenos Aires). Lo cobra `ExpenseSystem` en sus meses, vivas ahí o no. El primer mes de cobro de cada año se anota `diario.<id>.paga` o `diario.<id>.exenta`, y ese anotar manda el correo del año (`mail/casa_propia.json`).
- Arrendar tu casa (D7b-3b, `Economy.HomeRentalRules` y `HomeRentalSystem`, con `"arrendar_casa"` en `comprar`): `precios` (cambios sobre el arriendo típico de la comuna) y `postulantes_por_precio` (cuántos escriben con cada uno), `semanas_postulantes` y `semanas_postulantes_corredor`, `garantia_meses` (las opciones), la comisión del corredor que paga el dueño (`comision_meses` en meses de arriendo, `comision_contrato` como parte del total del contrato, `impuesto_comision`), `plazo_meses` del contrato, el aviso para pedir la casa (`aviso_meses`, `aviso_meses_por_ano`, `aviso_meses_maximo`; 0 = se va al terminar el contrato), `referencia_miente` (la referencia buena de alguien que no pagaba bien), `pide_rebaja`, `rebaja` y `acepta_al_medio` (quien pide pagar menos, cuánto menos y si acepta quedarse al medio), `conocido_en_comun` (que conozca a alguien de tu gente), `exento_renta_hasta_m2` (Chile, DFL2) y `edad_postulantes` [mínima, máxima]. Las listas parten vacías en el código (Newtonsoft suma lo del paquete a lo que ya tienen). Solo se publica si no vives ahí. Los postulantes son personajes nuevos (`FamilyFactory.CreateTenantApplicant`); tu arrendatario escribe por Mensajito con `"de": "arrendatario"`. Se anota `diario.casa.postulantes`, `diario.casa.arrendada` y `diario.casa.arriendo_termina`. Cuando el arriendo sale mal (D7b-3b-2, `Economy.RentTroubleRules`): `no_paga` (probabilidad de que deje de pagar), `no_paga_peso_referencia` [buena, tarde, mala], `no_paga_desde_meses` [desde, hasta], `paga_al_cobrar`, `acepta_cuotas`, `cuotas`, `abogado` (dinero del paquete), `juicio_meses` [desde, hasta], `restitucion_anticipada` (Chile) y `ley_cobro` (clave de texto). Se anota `diario.casa.atraso`, `diario.casa.cobro`, `diario.casa.pago_deuda`, `diario.casa.cuotas`, `diario.casa.demanda` y `diario.casa.lanzamiento`; los papeles `cobro_arriendo` (firmable) y `demanda_arriendo` van a Tu carpeta. Parte 2: `aviso_copiado` (probabilidad de que copien tu aviso al publicarlo, `Economy.CopiedListingRules`) y `precio_copiado` (precio del falso como parte del tuyo); quien cae escribe con `"de": "victima_aviso"` y se anota `diario.casa.aviso_copiado` o, si lo bajas a tiempo, `diario.casa.aviso_falso_bajado`; la denuncia guarda la marca `denuncia.aviso_copiado`. `reajuste_pide_medio` (`Economy.RentAdjustmentRules`): se anota `diario.casa.reajuste` o `diario.casa.reajuste_pide`. Al irse tu arrendatario dejas tu referencia (`Economy.TenantReviewRules`, `diario.casa.resena`), que reemplaza a `referencia_miente` cuando esa persona postula de nuevo.
- Vender tu casa (D7b-3c, `Economy.HomeSaleRules` y `HomeSaleSystem`, con `"vender_casa"` en `comprar`): `precios` (cambios sobre lo que vale), `meses_ofertas` (con corredor, uno por precio) y `meses_sin_corredor`, `ofertas_por_precio`, `visitas_por_precio` (idea 1), `ofrece_menos` y `rebaja` [desde, hasta], `acepta_al_medio`, `preaprobado`, `se_cae` y `se_cae_preaprobado`, `multa` (de la promesa o la seña, como parte del precio) y `sena_adelantada` (Argentina: la seña llega al firmar el boleto), `pasos` (cada uno con `id`, `meses`, `multa` si desde ahí hay multa o seña, y `se_cae` si al terminarlo se puede caer; sus textos `ui.vender.paso.<id>` y `ui.vender.paso.<id>_nota`), `comision` e `impuesto_comision`, `gastos_vendedor` (`id` y `parte_precio`; texto `ui.vender.gasto.<id>`), `prepago_meses_interes`, `ganancia_exenta` (en la unidad del país) e `impuesto_ganancia`, `oferta_sin_publicar` (al año) y `precio_sin_publicar` [desde, hasta], y `sugiere_bajar_meses`. Además `mostrar_en_pesos` en `comprar`: los precios de casas se muestran en pesos grandes con la unidad chica (Chile). Los compradores son personajes nuevos y escriben con `"de": "comprador"`. Se anota `diario.casa.ofertas`, `diario.casa.trato`, `diario.casa.credito_aprobado`, `diario.casa.venta_cae`, `diario.casa.venta_arrepentida`, `diario.casa.vendida` y `diario.casa.oferta_sin_publicar`; la liquidación queda en `Character.SoldHome`.
- Si dejas de pagar tu casa (D7b-3d, `Economy.HomeForeclosureRules` y `HomeForeclosureSystem`, con `"remate_casa"` en `comprar`): `meses_cobranza` (dividendos sin pagar con que llama cobranza), `meses_demanda` (con cuántos demanda el banco), `meses_remate` [desde, hasta] (de la demanda al remate), `meses_aviso` (antes del remate), `mora_mensual` (sobre los dividendos atrasados), `costas` (parte del saldo), `tope_precio` (hasta qué parte del valor llega el precio), `desierto`, `rebaja_desierto`, `meses_nuevo_remate`, `desiertos_para_banco`, `meses_entrega`, `edad_funcionarios` [desde, hasta] y `ley` (clave de texto del papel). Los momentos llevan `"fecha": "remate_casa"` y pasan cuando `jugador.remate_paso` es `'cobranza'` (con `"con": "cobranza"`), `'receptor'` (con `"con": "receptor"`), `'aviso'` o `'remate'`; cada opción termina con `jugador.remate_responder()`. `jugador.pagar_atrasados_casa()` paga lo atrasado (antes de la demanda) o todo lo que cobra el juicio (después) si le alcanza; `jugador.puede_pagar_atrasados_casa` dice si puede y `jugador.atrasados_casa` cuánto es. Las salidas (D7b-3d-3) van dentro de `remate_casa`: `repactar` (`anos_extra`, `acepta`, `acepta_demandado`, `con_trabajo`, `edad_maxima_fin`, `meses_entre`; `Economy.MortgageRescheduleRules`), `seguro_cesantia` (`prima` como parte del dividendo, `dividendos`, `carencia_meses`, `meses_en_pega`, `marcas` del despido sin culpa; `Economy.MortgageInsuranceRules`, cobra la prima o paga el dividendo justo antes de cobrarlo) y `pedir_plata` (`a_quien` con lugares de los chats, `carino`, `confianza`, `meses_sueldo_familia`, `meses_sueldo_amigo`, `edad_minima`; `Economy.HomeLoanRules`). Si alguien te presta se planta `semilla.te_prestaron_casa` con esa persona de testigo y te escribe por Mensajito (remitente `prestamista`); `jugador.prestamo_casa` es lo que le debes en pesos de hoy, `jugador.devolver_prestamo_casa()` le devuelve todo si te alcanza y `jugador.olvidar_prestamo_casa()` cierra la deuda sin pagar. Se anota `diario.remate.repactado`, `diario.remate.repactar_no`, `diario.remate.seguro_contratado`, `diario.remate.seguro_paga`, `diario.remate.seguro_caido` y `diario.remate.prestamo`. `jugador.casa_en_juicio` es verdadero desde la demanda hasta el remate (pone el diario con el aviso de remate en la mesa, `escena.casa.aviso_remate`). Se anota `diario.remate.cobranza`, `diario.remate.demanda`, `diario.remate.aviso`, `diario.remate.desierto`, `diario.remate.rematada`, `diario.remate.entregada` y `diario.remate.pagado`; el papel `demanda_hipotecaria` va a la carpeta y la liquidación queda en `Character.ForeclosedHome`. Lo que cambia por país (D7b-3d-4, Argentina): `cobra_todo` (al demandar, el banco cobra el crédito entero y no solo lo atrasado; pagarlo deja la casa sin hipoteca), `base_valor` (el mínimo del primer remate como parte de lo que vale la casa; sin él, lo que se debe al banco), `sin_base_tras` (tras cuántos remates desiertos el siguiente es sin base; entonces el banco no se queda con la casa), `repactar.tope_plazo` (hasta qué parte del plazo original se puede alargar), `pareja_paga` (qué parte de la cuota pone tu pareja si acepta, con el cariño y la confianza de `suma_pareja` y el tope `maximo_dividendo_sueldo` de su sueldo; `Economy.HomePartnerPayRules`, anota `diario.remate.pareja_paga` y `diario.remate.pareja_deja`) y `mide_sueldo` (la pantalla muestra qué parte de tu sueldo se lleva la cuota, la salida de vender antes y el paso de la entrega). Si se vende la casa en pleno juicio, el precio también paga la mora y las costas.

#### Supermercado (`economia.supermercado`)

La comida tampoco es un monto fijo: el jugador **elige su compra** en un evento (`jugador.elegir_compra('compra.basica')`) y cada mes paga esa compra para todos los que comen en su casa.

```json
"supermercado": { "factor_hijo": 1, "compras": [
  { "id": "compra.justa", "costo_persona": 73152 },
  { "id": "compra.basica", "costo_persona": 90384 },
  { "id": "compra.con_antojos", "costo_persona": 107616 }
] }
```

- `costo_persona`: lo que cuesta esa compra al mes para una persona, en dinero de los paquetes. Sale de la canasta básica oficial del país (ver `SOURCES.md`).
- Cada mes paga `costo_persona × (1 + pareja + hijos menores × factor_hijo)`, la mitad si tiene pareja, como una línea de sus gastos con el id de la compra (que es también su clave en `lang/`).
- `factor_hijo`: cuánto come un hijo menor comparado con un adulto (1 = lo mismo; en Argentina la canasta se mide por "adulto equivalente" y un niño come menos).
- Solo se cobra mientras vive por su cuenta (`vive_independiente`); en la casa de su familia, la comida va en el aporte a la casa. Si todavía no elige, no se cobra: el evento `evento.armar_compra` le pregunta apenas se va a vivir solo, y `evento.revisar_compra` le pregunta de vez en cuando si sigue igual.
- Todo país debe tener las compras que usan los eventos. El `id` empieza con `compra.`. Cada compra puede traer `aporta` y `meses`, igual que las opciones de los servicios (ver "Lo que ganas y lo que pierdes" más abajo).

#### Servicios que contrata el jugador (`economia.servicios`)

Lo que se paga cada mes porque el jugador lo **contrató** (el plan del celular; después internet, el gimnasio...). Nada se cobra si no lo contrató: lo elige en un evento con `jugador.contratar('servicio.celular.prepago')`, y lo puede cambiar (contratar otra opción del mismo servicio) o cancelar (`jugador.cancelar_servicio('servicio.celular')`).

```json
"servicios": [
  { "id": "servicio.celular", "condiciones": "jugador.tiene_celular || jugador.servicio('servicio.celular') != 'servicio.celular.prepago'", "opciones": [
    { "id": "servicio.celular.prepago", "precio": 5990 },
    { "id": "servicio.celular.plan", "precio": 12990 },
    { "id": "servicio.celular.plan_ilimitado", "precio": 20990 }
  ] }
]
```

- `precio`: lo que cuesta al mes, en dinero de los paquetes (con fuente en `SOURCES.md`). Cada mes es una línea de los gastos con el id de la opción, que es también su clave en `lang/`.
- El id del servicio empieza con `servicio.` y el de cada opción, con el id de su servicio (`servicio.celular.plan`).
- `condiciones` (opcional): cuándo se cobra lo contratado. En el celular, el prepago solo se paga si tiene celular (si se lo robaron, no carga), pero un plan sigue llegando en la boleta.
- `compartido` (opcional): se divide en dos si tiene pareja.
- `presupuesto` (opcional, D6-3b): en qué grupo de tu presupuesto se ve y se cambia: `casa`, `moverte` o `tu` (la comida es la compra del súper). Cada opción de un servicio con `presupuesto`, y cada compra del súper, necesita en `lang/` su nombre corto (`<id>.corto`, como "Cuidando") y lo que ganas (`<id>.ganas`), lo que pierdes (`<id>.pierdes`) o las dos cosas, sin montos: el presupuesto agrega solo cuánto ahorras o pagas de más comparado con lo que tienes hoy. El servicio mismo necesita su nombre (`servicio.cuentas`: "Luz, agua y gas"). Sin `presupuesto`, el gasto solo se ve en el presupuesto, en "Lo demás".
- `icono` (opcional, D15-3h2): el emoji del servicio en tu presupuesto, siempre junto a su nombre (su PNG de Twemoji va en `unity/Assets/MistakesLife/Resources/Iconos`). Todo servicio con `presupuesto` lo lleva, y `economia.supermercado` lleva el suyo (`"icono": "🛒"`); la prueba `CadaGastoQueSeCambia_TieneSuIconoConSuImagen` lo revisa.
- **Cambiar un gasto en el presupuesto** (D15-3h2, decisión de Isaias del 04-12-2026): lo que el jugador cambia en Tu presupuesto rige desde el mes siguiente y cada gasto se cambia una sola vez al mes (`BudgetRules`; el cambio espera en `Character.PendingBudget` y empieza al cobrar los gastos del mes). La primera vez que elige un gasto rige al tiro. Cada cambio deja en el diario `diario.presupuesto.<última parte del id>` (`diario.presupuesto.celular`, `diario.presupuesto.compra`): si un correo la escucha con `al_anotar` (la compañía de celular y la de internet confirman el cambio), el comprobante lleva el timbre "Contratado"; si no, "Decidido". Un servicio nuevo con `presupuesto` necesita esa línea en `lang/` y, si en la vida real una empresa lo confirma, su correo. Lo que cambian los efectos (`jugador.contratar`, `jugador.elegir_compra`) sigue rigiendo al tiro.
- `cantidad` (opcional): una expresión que dice por cuántos se paga cada mes. El jardín se paga por cada hijo chico (`"jugador.hijos_en_casa_entre(0, 3)"`) y el colegio por cada hijo en edad escolar (`"jugador.hijos_en_casa_entre(4, 17)"`). Si da 0, ese mes no se cobra. Si falta, se paga una vez.
- Servicios que ya existen: `servicio.celular` (prepago, plan, plan_ilimitado) `servicio.transporte` (caminando, bus, bus_y_metro: el pasaje por 44 viajes al mes) `servicio.internet` (basico, rapido; compartido) `servicio.cuentas` (cuidando, normal, sin_cuidar: luz, agua y gas; compartido; no se cobra si el arriendo incluye las cuentas) `servicio.jardin_hijos` (en_casa, publico, particular; por cada hijo de 0 a 3 años; compartido) `servicio.colegio_hijos` (gratuito, copago, particular; por cada hijo de 4 a 17 años; compartido) `servicio.compras` (en_persona, a_domicilio: el despacho de dos compras al mes; compartido) `servicio.ayuda_casa` (sin_ayuda, un_dia, media_jornada: trabajadora de casa particular con contrato; compartido) y, solo en Chile, `servicio.personales` (austero, normal, gustos: ropa, salidas y cuidado personal) y `servicio.arancel` (gratuidad, familia, y por institución `pago_*`, `brecha_*` que es lo que no cubre el CAE, y `mitad_*` al pasarse de la duración formal con gratuidad; solo se cobra mientras estudia).
- Todo país debe tener los servicios y opciones que usan los eventos.

#### Tiempo libre (`tiempo_libre`)

12-12-2026 (acordado con Isaias): cuántos tiempos libres tiene el jugador cada mes para hacer cosas con el tiempo parado. Sale de su vida (`Life.FreeTimeRules.Breakdown`):

```json
"tiempo_libre": {
  "base": 16, "tope": 12, "minimo": 1,
  "causas": [
    { "id": "tiempo.pega", "icono": "💼", "condiciones": "jugador.trabaja", "cuanto": "8" },
    { "id": "tiempo.traslado", "icono": "🚇", "condiciones": "jugador.traslado > 0", "cuanto": "jugador.traslado" },
    { "id": "tiempo.casa", "icono": "🏠", "condiciones": "jugador.tiene('vive_independiente')", "cuanto": "si(jugador.vive_con_pareja, 2, 3)" }
  ]
}
```

- `base`: los de un mes sin nada encima. `tope` (hasta 12) y `minimo`: el total queda entre ellos, aunque pague todo lo que devuelve tiempo o su vida esté llena.
- `causas`: cada una con su id (`tiempo.`; es la clave de su nombre, y `id.detalle` la de su frase), su emoji (con su imagen en `Resources/Iconos`), cuándo cuenta y `cuanto` se lleva (una expresión). Se muestran de la que más se lleva a la que menos.
- Lo que devuelve tiempo son los servicios con `"aporta": { "tiempo_libre": n }`.
- Sin `tiempo_libre`, el jugador de ese país no tiene tiempo libre que gastar. Antes del colegio (sin horario) es 0.

#### Lo que ganas y lo que pierdes con cada gasto (`aporta`, `meses`)

D6-3 (acordado con Isaias el 28-11-2026): cada opción de un servicio y cada compra del súper puede decir lo que le da y le quita al jugador **mientras la paga**, además de su precio. Se suma a lo que aporta su horario (ver "Tu horario"), como una actividad más (`Economy.HouseholdChoiceRules`):

```json
{ "id": "servicio.cuentas.cuidando", "precio": 90070, "aporta": { "energia": -3, "salud": -1 }, "meses": [6, 7, 8] }
```

- `aporta`: de -3 a 3. `animo`, `mente` y `salud` se mueven como con el horario (el ánimo cada semana, la mente y la salud cada mes); `energia` cambia la energía hacia la que lleva su vida; `carino` mueve cada mes el cariño con sus amistades, en las dos direcciones; `tiempo_libre` son los tiempos libres que te devuelve cada mes (súper a domicilio, ayuda en la casa, jardín; ver "Tiempo libre").
- `meses` (opcional): solo aporta en esos meses, de 1 a 12. Por ejemplo, el frío de invierno al cuidar la luz y el gas.
- Solo cuenta lo que de verdad se cobra ese mes: el servicio contratado con sus `condiciones`, y la compra mientras vive por su cuenta.
- En Chile y Argentina: cuidar la luz y el gas deja frío en invierno; dejarlas sin cuidar abriga; ir a pie da salud y cansa; internet ayuda a estudiar y trabajar (más el rápido); el plan con gigas libres sube el ánimo; los gastos personales austeros bajan el ánimo y enfrían a las amistades, y los gustos al revés; la compra justa y la con antojos bajan la salud de a poco (la con antojos sube el ánimo). Lo demás se ve en momentos: llegar tarde a la pega en micro o a pie (`evento.llegas_tarde`) y quedarse sin saldo con el prepago (`evento.sin_saldo`). Cuánto mueve cada uno se calibra al final.

#### Salud (`economia.salud`)

El sistema de salud del país: una previsión **pública** con tramos según lo que gana cada uno, **planes privados** que el jugador puede contratar, y lo que cuesta cada **atención** según la previsión. Todos empiezan en la pública (en Chile, Fonasa); nadie paga un plan que no contrató.

```json
"salud": {
  "publico": "prevision.chile.fonasa",
  "sin_ingresos": "prevision.chile.fonasa.tramo_a",
  "tramos": [
    { "id": "prevision.chile.fonasa.tramo_b", "hasta_sueldos_minimos": 1 },
    { "id": "prevision.chile.fonasa.tramo_c", "hasta_sueldos_minimos": 1.46 },
    { "id": "prevision.chile.fonasa.tramo_d" }
  ],
  "descuento": "descuento.chile.salud",
  "descuento_adicional": "descuento.chile.salud_adicional",
  "cotizacion_honorarios": 0.056,
  "planes": [ { "id": "prevision.chile.isapre.preferente", "precio_base": 80614, "cobertura": 0.9 } ],
  "factores_edad": [ { "desde": 0, "factor": 0.6 }, { "desde": 25, "factor": 1.0 }, { "desde": 65, "factor": 2.4 } ],
  "atenciones": [
    { "id": "atencion.chile.cesfam", "precio": 0, "solo_publico": true },
    { "id": "atencion.chile.consulta_particular", "precio": 32500, "bono_publico": 7440 }
  ]
}
```

- `publico` y `sin_ingresos`: la previsión pública y su tramo para quien no tiene ingresos con cotizaciones (sin trabajo o informal, sin pensión). Los ids de los tramos empiezan con el id de la previsión pública.
- `tramos`: de menor a mayor; cada uno llega `hasta_sueldos_minimos` veces el sueldo mínimo de ingreso (el sueldo de un trabajo con contrato u honorarios, o la pensión). El último no lleva tope.
- `descuento`: la cotización de salud de `economia.liquidacion.dependiente`. Con un plan privado más caro que esa cotización, el empleador descuenta también la diferencia en la línea `descuento_adicional`, que rebaja el impuesto solo hasta la tasa de salud sobre el tope imponible.
- `cotizacion_honorarios`: la parte de lo boleteado que ya va a salud con la retención. Quien trabaja a honorarios con un plan privado paga aparte, en los gastos del mes, solo lo que falta; sin trabajo o informal, el plan entero (con el id del plan como línea).
- `planes`: los planes privados, con su `precio_base` al mes (dinero de los paquetes) y la `cobertura` de cada atención (0,9 = paga el 90 %). El precio del plan es el precio base por el factor de la edad (`factores_edad`, desde esa edad).
- `atenciones`: lo que cuesta cada una sin cobertura (`precio`). Con un plan privado se paga el precio menos lo que cubre el plan; en la pública con ingresos se paga el `bono_publico` (si falta, el precio); en el tramo sin ingresos no se compran bonos y se paga el precio. `solo_publico`: solo la usa quien está en la pública (el consultorio). Ids `atencion.<país>.<nombre>`.
- Todos los ids (previsión, tramos, planes, atenciones y `descuento_adicional`) necesitan su texto en `lang/`.

#### Declaración anual de impuestos (`economia.declaracion_anual`)

```json
"declaracion_anual": {
  "mes": 4,
  "tramos": [ { "desde": 0, "tasa": 0 }, { "desde": 11178000, "tasa": 0.04 } ],
  "gastos_presuntos_honorarios": 0.3, "tope_gastos_presuntos": 12420000,
  "base_cotizacion_honorarios": 0.8, "tasa_cotizacion_honorarios": 0.17,
  "multa_atraso": 0.1
}
```

- Cada liquidación se suma a lo ganado en el año. Al empezar el `mes` de declarar, se calcula la declaración del año anterior de quien tuvo **honorarios** (quien solo tuvo contrato ya pagó su impuesto cada mes y no declara, como en Chile).
- Renta = sueldos (sin las cotizaciones que rebajan impuesto) + honorarios − gastos presuntos (con su tope) − cotizaciones de los honorarios. El impuesto se calcula con los `tramos` anuales.
- Saldo = lo ya pagado (impuesto mensual y retenciones) − impuesto − cotizaciones de honorarios. Si es positivo hay devolución; si es negativo, hay que pagar.
- El jugador la tiene pendiente (`jugador.declaracion_pendiente`) hasta aceptarla con `jugador.declarar()` en un evento. Los demás personajes declaran solos.
- Hay plazo hasta que empieza el mes siguiente. Si no declaró y debía, paga lo que debía más la `multa_atraso`; si le tocaba devolución, la pierde.
- Textos obligatorios del diario: `diario.impuestos.devolucion`, `diario.impuestos.pago`, `diario.impuestos.multa` y `diario.impuestos.devolucion_perdida`.

#### Jubilación (`economia.jubilacion`)

```json
"jubilacion": {
  "cuenta_individual": {
    "descuento": "descuento.chile.afp", "parte_a_la_cuenta": 0.897, "tasa_honorarios": 0.1,
    "rentabilidad_real_anual": 0.035, "anos_de_pension": 22
  },
  "pension_universal": { "monto": 224004, "completa_hasta": 789139, "sin_pension_desde": 1252602 }
}
```

- Las dos partes son opcionales: cada país arma su sistema con las que tenga.
- `cuenta_individual` (capitalización, como las AFP): cada mes, quien recibe sueldo con contrato ahorra en su fondo la `parte_a_la_cuenta` del `descuento` de su liquidación (el resto es comisión y seguro). Quien trabaja a honorarios ahorra al declarar: `tasa_honorarios` sobre la base de cotización de `declaracion_anual`. El fondo gana `rentabilidad_real_anual` (por sobre la inflación) cada mes.
- El fondo y la pensión se guardan en dinero de los paquetes (como la UF): la inflación no los achica.
- Al jubilarse (`jugador.jubilarse()` en un evento), el fondo se convierte en una pensión fija mensual que dura `anos_de_pension` ganando la misma rentabilidad (como una renta vitalicia). Con `anos_de_pension_mujeres` y `anos_de_pension_hombres` (opcionales) cada sexo usa los suyos: la esperanza de vida a la edad en que se jubila (en Chile, 27 años las mujeres a los 60 y 19 los hombres a los 65, INE 2024). Desde el mes siguiente se paga cada mes.
- `pension_universal` (como la PGU): quien la pidió (`jugador.recibir_pension_universal()`) recibe el `monto` completo si su pensión propia llega hasta `completa_hasta`; desde ahí baja en línea recta hasta 0 en `sin_pension_desde`. Montos mensuales en dinero de los paquetes.
- El descuento de `cuenta_individual` debe estar en `liquidacion.dependiente`.
- `reparto` (como la ANSES de Argentina), en vez de `cuenta_individual` (un país tiene uno de los dos): el `descuento` no se ahorra en una cuenta. Cada mes con sueldo con contrato suma un mes de aportes y actualiza el sueldo promedio de los últimos `anos_promedio` años (en dinero de los paquetes). Al jubilarse, sin `anos_minimos` de aportes no hay pensión propia; con ellos, la pensión es `base_universal` + `porcentaje_por_ano` × años × sueldo promedio, y al menos la `minima`. Quien trabaja a honorarios (monotributo) todavía no suma años.

```json
"reparto": { "descuento": "descuento.argentina.jubilacion", "anos_minimos": 30, "porcentaje_por_ano": 0.015,
  "anos_promedio": 10, "base_universal": 112000, "minima": 245000 },
"pension_universal": { "monto": 196000, "completa_hasta": 0, "sin_pension_desde": 1 }
```

- Con `completa_hasta: 0` y `sin_pension_desde: 1`, la pensión universal es solo para quien no tiene pensión propia (como la PUAM).

#### Seguro de desempleo (`economia.seguro_desempleo`)

El seguro que paga cuando alguien con contrato pierde su trabajo. El núcleo solo sabe que existe; **cómo se llama y sus reglas vienen del paquete de cada país** (en Chile es el Seguro de Cesantía de la AFC; en otro país tendrá otro nombre y otras reglas, en su propio paquete y en sus textos). El jugador no hace nada: se cobra solo (`sistema.seguro_desempleo`, después de las pensiones).

```json
"seguro_desempleo": {
  "descuento": "descuento.chile.seguro_cesantia",
  "aporte_empleador_cuenta": 0.016,
  "cotizaciones_minimas": 10,
  "meses_promedio": 10,
  "pagos": [0.70, 0.60, 0.45, 0.40, 0.35, 0.30],
  "fondo_solidario": {
    "marcas": ["despedido_necesidades", "despedido_quiebra"],
    "meses_seguidos_ultimo_empleador": 3,
    "pagos": 5,
    "minimo_primer_pago": 301201,
    "maximo_primer_pago": 1004003
  },
  "diario_primer_pago": "diario.chile.seguro_cesantia.primer_pago",
  "diario_ultimo_pago": "diario.chile.seguro_cesantia.ultimo_pago",
  "diario_sin_derecho": "diario.chile.seguro_cesantia.sin_derecho",
  "diario_retiro_al_jubilar": "diario.chile.seguro_cesantia.retiro"
}
```

- Cada mes con sueldo con contrato se ahorra en la cuenta propia el `descuento` de la liquidación más el aporte del empleador (`aporte_empleador_cuenta`, sobre el mismo sueldo), en dinero de los paquetes. Suma una cotización y el sueldo entra al promedio de los últimos `meses_promedio` meses. A honorarios o sin contrato no hay seguro.
- La semana después de quedar sin ese trabajo nace el **cobro**. Sin `cotizaciones_minimas` (contadas desde el último cobro) no hay pagos y el diario lo dice (`diario_sin_derecho`); la plata sigue en la cuenta.
- Desde el mes siguiente, al empezar cada mes, se deposita `pagos[n]` del sueldo promedio. Lo paga la cuenta mientras alcance; después del último porcentaje sigue con el último mientras quede saldo.
- `fondo_solidario` (opcional): si la cuenta no alcanza, el jugador tiene una de las `marcas` (despido sin culpa suya) y llevaba `meses_seguidos_ultimo_empleador`, el fondo completa los primeros `pagos` pagos, con un mínimo y un máximo (los del primer pago; los siguientes bajan en la misma proporción que su porcentaje).
- Un trabajo nuevo termina el cobro; al jubilarse, lo que queda en la cuenta se retira de una vez (`diario_retiro_al_jubilar`). El primer y el último pago se anotan en el diario, para que los correos del país los escuchen (`al_anotar`).
- Cada pago queda guardado con su fecha, su número y la parte que puso el fondo, para que el banco lo muestre como movimiento (serie D).

| En el lenguaje | Qué es |
|---|---|
| `jugador.seguro_desempleo_saldo` | Lo que tiene en la cuenta del seguro, a precios de hoy |
| `jugador.cobrando_seguro_desempleo` | Si está sin trabajo y todavía le quedan pagos por recibir |
| `jugador.pagos_seguro_desempleo`, `jugador.ultimo_pago_seguro_desempleo` | Cuántos pagos lleva por el último trabajo que perdió, y cuánto fue el último |

#### Bancos y tu cuenta (`economia.bancos`, D6-1b)

Los bancos donde el jugador abre su cuenta. Sin cuenta maneja efectivo (la cabecera muestra monedas); con cuenta, **cada peso que entra o sale queda anotado en la cartola** con su fecha, su causa y de quién o de qué. Un país sin `bancos` funciona como antes: efectivo de niño, cuenta de grande, sin cartola.

```json
"bancos": {
  "edad_minima": 18,
  "lista": [
    { "id": "banco.chile.nacional", "tipo": "estatal", "cuenta": "cuenta.vista", "mantencion": 0 },
    { "id": "banco.chile.pacifico", "tipo": "grande", "cuenta": "cuenta.corriente", "mantencion": 7900, "renta_minima": 600000, "pide_contrato": true }
  ],
  "diario_cuenta_abierta": "diario.chile.banco.cuenta_abierta",
  "diario_rechazo_contrato": "diario.chile.banco.rechazo_contrato",
  "diario_rechazo_renta": "diario.chile.banco.rechazo_renta",
  "diario_rechazo_edad": "diario.chile.banco.rechazo_edad"
}
```

- `tipo`: `estatal`, `grande` o `digital` (el color de su logo). `cuenta`: la clave del tipo de cuenta que da. El nombre del banco va en la tabla de idioma con su id. `lineas` (opcional): las claves de lo bueno y lo malo del banco, una frase por línea, para su tarjeta en la pantalla donde se elige.
- En Unity, el momento a pedido que abre una cuenta (sus opciones usan `jugador.abrir_cuenta`) no saca la carta: abre la pantalla del banco con las tarjetas de cada banco (`LifePresenter.BankOffers()`, y al elegir `OpenAccount(id)`), donde el banco que no te abre dice por qué.
- `mantencion` y `renta_minima` van en dinero de los paquetes (suben con la inflación). La mantención se cobra sola cada mes junto a los gastos (`movimiento.mantencion`) y sale en Tu dinero.
- Si el jugador no cumple (edad, contrato o sueldo líquido de su última liquidación), el banco dice que no y queda en el diario con el motivo.
- Al abrir la cuenta, la plata que tenía en efectivo queda como primer movimiento (`movimiento.deposito_inicial`). La cartola guarda los últimos dos años.
- En el código, todo cambio de plata pasa por `Character.Move(fecha, causa, monto, detalle)`: la causa es una clave de idioma (`movimiento.remuneracion`, el id del gasto, el id de la acción o el texto de la opción que eligió el jugador) y el detalle un id de contenido (la empresa, la deuda, el banco). No cambies `Money` directo en la simulación.

| En el lenguaje | Qué es |
|---|---|
| `jugador.tiene_cuenta` | Si ya tiene su cuenta en el banco |
| `jugador.banco` | El id del banco de su cuenta, o `nada` |
| `jugador.abrir_cuenta('banco.chile.nacional')` | Pide abrir su cuenta en ese banco (efecto). Si no cumple, no se abre y queda el rechazo en el diario |

##### Tu puntaje (`economia.bancos.puntaje`, D6-2a)

Con la cuenta, el banco le pone nota a cómo pagas, de 1 a 999 (`CreditScoreRules`). Cada mes, después de las deudas, el puntaje se acerca a un objetivo que sale de la vida del jugador: sube de a poco y baja rápido. Un país sin `puntaje` no muestra la pestaña.

```json
"puntaje": {
  "inicial": 500,
  "por_mes_al_dia": 6, "meses_al_dia_maximo": 36,
  "por_ano_con_cuenta": 15, "anos_con_cuenta_maximo": 10,
  "maximo_cuotas_sueldo": 0.25, "por_punto_sobre_maximo": 8,
  "por_mes_atrasado": 80,
  "maximo_en_registro": 250,
  "sube_al_mes": 12, "baja_al_mes": 60,
  "registro": "puntaje.registro.chile",
  "tramos": [{ "desde": 1, "frase": "puntaje.tramo.riesgo_alto" }, { "desde": 400, "frase": "puntaje.tramo.regular" }]
}
```

- Objetivo = `inicial` + meses seguidos al día × `por_mes_al_dia` + años con cuenta × `por_ano_con_cuenta` − meses de atraso de la cuota más atrasada × `por_mes_atrasado` − puntos porcentuales de cuotas sobre `maximo_cuotas_sueldo` × `por_punto_sobre_maximo`. En el registro de morosos (`Character.Delinquent`), como mucho `maximo_en_registro`.
- `registro`: la clave del nombre del registro de morosos del país ("DICOM"). `tramos`: del más bajo al más alto; el primero parte en 1.

##### El crédito de consumo (`economia.bancos.consumo`, D6-2b)

El jugador lo pide en su banco, en la pestaña "Crédito": elige cuánto y en cuántas cuotas, ve la cuota, qué parte de su sueldo se lleva y el total, y el banco contesta al tiro (`ConsumerLoanRules`). Un país sin `consumo`, o un banco sin `consumo_maximo`, no muestra la pestaña.

```json
"consumo": {
  "deuda": "deuda.chile.consumo",
  "montos": [300000, 500000, 1000000],
  "plazos": [12, 24, 36, 48],
  "maximo_cuotas_sueldo": 0.25,
  "meses_trabajo_minimo": 6,
  "impuesto_por_mes": 0.00066, "impuesto_maximo": 0.008,
  "diario_aprobado": "diario.chile.banco.credito_aprobado"
}
```

- `prepago` (opcional): pagar el crédito antes (`LoanPrepaymentRules`). `meses_interes` (cuántos meses de interés de lo adelantado cobra el banco), `comision` (qué parte de lo adelantado cobra), `minimo_parte` (la menor parte de la deuda que se puede adelantar) y `gratis_desde_parte` con `gratis_desde_meses` (pagarlo entero no cuesta nada después de esa parte del plazo y de esos meses). Sin él, no se ofrece.
- En cada banco de `lista`: `consumo_maximo` (lo más que presta, en dinero de los paquetes; 0 o sin él, no presta) y `consumo_puntaje_minimo` (el puntaje que pide).
- `deuda`: el tipo de `economia.deudas` que queda; debe entregar dinero y pagarse en cuotas fijas. Su `tasa_anual` es el interés del crédito. Si ya tiene una deuda de ese tipo, el crédito nuevo se junta con ella y vuelve a tener las cuotas elegidas.
- `montos`: lo que se puede pedir, de menor a mayor (el primero es el mínimo); se muestran los que no pasan el máximo de su banco.
- El impuesto (`impuesto_por_mes` por cada cuota, hasta `impuesto_maximo`) se suma a lo que debe; la plata que le llega es lo pedido (movimiento `movimiento.prestamo`).
- El banco dice que no, en este orden: está en el registro de morosos, tiene una cuota atrasada, no tiene sueldo que se pueda demostrar (sin trabajo o informal), lleva menos de `meses_trabajo_minimo` meses en su trabajo, su puntaje es menor que el de su banco, pide más de lo que presta su banco o menos del mínimo, o la cuota junto a lo que ya paga en deudas pasa `maximo_cuotas_sueldo` de su sueldo líquido. En los dos últimos casos ofrece lo más que sí le presta en esas cuotas.
- La cuota y el total que se muestran son los que después cobra el sistema de deudas, mes a mes.

##### Las tarjetas de crédito (`economia.bancos.tarjetas`, D6-2c)

El jugador las pide en su banco, en la pestaña "Crédito" (arriba elige entre "Crédito" y "Tarjeta"): ve las que da su banco, cada una con su cupo, lo que pide y si se la darían, y el banco contesta al tiro (`CreditCardRules`). Un país sin `tarjetas`, o un banco sin `tarjetas`, no las muestra.

```json
"tarjetas": {
  "deuda": "deuda.chile.tarjeta",
  "lista": [
    { "id": "tarjeta.chile.clasica", "renta_minima": 400000, "puntaje_minimo": 600, "cupo_veces_sueldo": 1.5 },
    { "id": "tarjeta.chile.gold", "renta_minima": 750000, "puntaje_minimo": 600, "cupo_veces_sueldo": 2 }
  ],
  "diario_aprobada": "diario.chile.banco.tarjeta_aprobada"
}
```

- En cada banco de `lista`: `tarjetas`, los ids de las que da.
- En cada banco de `lista`, `linea_veces_sueldo`: si su cuenta trae línea de crédito y de cuántos sueldos (ver `deuda_por_deficit` en `economia.gastos`).
- `lista`: de la más simple a la más alta. El id parte con `tarjeta.` y su nombre va en la tabla de idioma. `renta_minima` va en dinero de los paquetes (se pasa al de hoy y se redondea hacia abajo a $10.000); `cupo_veces_sueldo` multiplica el sueldo líquido del último mes.
- `deuda`: el tipo de `economia.deudas` donde queda lo que se debe en la tarjeta; no entrega dinero y tiene pago mínimo (rotativa).
- El banco dice que no, en este orden: ya tiene esa tarjeta o una más alta, su banco no la da, está en el registro de morosos, tiene una cuota atrasada, no tiene sueldo que se pueda demostrar, su sueldo es menor que `renta_minima` o su puntaje menor que `puntaje_minimo`. Con una tarjeta puede pedir una más alta: el banco la cambia y le sube el cupo.
- La tarjeta y su cupo quedan en la cuenta (`BankAccount.Card`, `CardLimit`), y el personaje queda con la marca `tarjeta_credito` (la miran los eventos y el estado de cuenta del correo).
- `gastos`: los gastos del mes que el jugador puede pagar con la tarjeta: ids de `economia.servicios`, `"supermercado"` (la compra del mes) y `"plan_salud"` (el plan privado que paga él). Él elige cuáles; desde el mes siguiente se cargan a la tarjeta mientras le alcance el cupo (si no, salen de la cuenta).
- Usarla (`CreditCardRules`, `CreditCardSystem`): lo cargado en el mes llega en el estado de cuenta al empezar el mes siguiente, junto a lo que ya debía en la tarjeta. Si eligió pagar el total y le alcanza, sale de su cuenta (`movimiento.pago_tarjeta`) sin interés. Si eligió el mínimo, o no le alcanza, lo cargado pasa a `deuda`, que cobra su interés y su pago mínimo como toda deuda rotativa; `diario_minimo` es la línea del diario cuando quería pagar el total y no le alcanzó. Lo que debe ocupa cupo. En el registro de morosos o con una cuota atrasada, la tarjeta no pasa.
| `jugador.puede_abrir_cuenta('banco.chile.pacifico')` | Si ese banco le abriría la cuenta hoy |

##### El ahorro (`economia.bancos.ahorro`, D6-3c)

El jugador ahorra en su banco, en la pestaña "Ahorro": abre metas, guarda plata en ellas, la saca y elige cuánto del sueldo se aparta apenas llega (`SavingsRules`, `SavingsSystem`). Un país sin `ahorro` no la muestra.

```json
"ahorro": {
  "productos": [
    { "id": "ahorro.chile.cuenta", "tipo": "cuenta", "tasa_real": 0.003 },
    { "id": "ahorro.chile.deposito", "tipo": "deposito", "tasa_real": 0.01, "plazos_dias": [30, 90, 365] },
    { "id": "ahorro.chile.fondo", "tipo": "fondo", "tasa_real": 0.008, "variacion_anual": 0.05, "parte_golpe": 0.1 }
  ],
  "metas": [
    { "id": "meta.emergencia", "sueldos": 3, "producto": "ahorro.chile.cuenta" },
    { "id": "meta.pie_casa", "monto": 9600000, "producto": "ahorro.chile.deposito" },
    { "id": "meta.libre", "producto": "ahorro.chile.cuenta" }
  ],
  "apartar": [0, 0.05, 0.1, 0.2],
  "meta_apartado": "meta.libre",
  "diario_meta_cumplida": "diario.ahorro.meta_cumplida",
  "diario_deposito_vencido": "diario.ahorro.deposito_vencido"
}
```

- `productos`: el id parte con `ahorro.`; su nombre va en la tabla de idioma, y en textos opcionales `<id>.nota` (cuándo se saca), `<id>.ganas` y `<id>.pierdes` (en verde y en rojo; `{0}` es cuánto más que la cuenta de ahorro tendrías en un año). `tipo`: `cuenta` (se saca cuando quieras), `deposito` (no se saca hasta que vence; necesita `plazos_dias`) o `fondo` (se saca al tiro, pero se mueve). Cada mes ganan la inflación del país más `tasa_real` (ya sin comisión, de -0,15 a 0,1: en Argentina el plazo fijo y el money market suelen pagar menos que la inflación). Lo que paga una tasa fija en pesos sin seguir a la inflación lleva `tasa_nominal` en vez de `tasa_real` (la caja de ahorro argentina no paga nada: `"tasa_nominal": 0`, así que con los precios subiendo pierde valor). El depósito deja fija su tasa al abrirlo; al vencer se paga si el jugador pidió sacarlo (`movimiento.vence_deposito`) o se renueva solo con la tasa de ese día. El fondo suma cada mes un número al azar entre `-variacion_anual` y `variacion_anual` a su tasa, y en una recesión o crisis baja `parte_golpe` del `golpe_fondos` de la fase.
- `metas`: el id parte con `meta.`; su nombre va en la tabla de idioma, con `<id>.nota` y `<id>.ganas` (opcionales). La meta va en `sueldos` (sueldos líquidos del último mes, al abrirla) o en `monto` (dinero de los paquetes); sin ninguno, no tiene monto. `producto` es dónde se propone guardarla. Una meta de cada tipo a la vez.
- `apartar`: las partes del sueldo que se pueden apartar (la primera es 0). Se aparta el mes que llega el sueldo, antes de los gastos, a la primera meta sin cumplir que no sea un depósito (o a `meta_apartado`, que se abre sola); si después la cuenta queda en rojo, ese mes no se aparta.
- Movimientos de la cartola: `movimiento.ahorro` (guardas), `movimiento.apartado` (del sueldo), `movimiento.rescate_ahorro` (sacas) y `movimiento.vence_deposito`. Lo ahorrado se hereda.

| Variable | Qué es |
|---|---|
| `jugador.ahorro` | Lo que tiene ahorrado en todas sus metas, en dinero de hoy |
| `jugador.tiene_libreta` | Si tiene plata en una cuenta de ahorro (en la mesa, `escena.casa.libreta_ahorro`) |
| `jugador.tiene_deposito` | Si tiene un depósito a plazo corriendo (en la mesa, `escena.casa.certificado_deposito`) |

#### Ciclo económico (`economia.ciclo`)

```json
"ciclo": {
  "fase_inicial": "economia.ciclo.normal",
  "fases": [
    { "id": "economia.ciclo.normal", "cambio_anual": { "economia.ciclo.recesion": 0.1 } },
    { "id": "economia.ciclo.recesion", "golpe_fondos": -0.08,
      "cambio_anual": { "economia.ciclo.normal": 0.6, "economia.ciclo.crisis": 0.1 } },
    { "id": "economia.ciclo.crisis", "inflacion": "economia.inflacion.alta", "golpe_fondos": -0.2,
      "cambio_anual": { "economia.ciclo.normal": 0.5 } }
  ]
}
```

- Funciona como los regímenes de inflación: cada mes, el país puede pasar a otra fase con las probabilidades de `cambio_anual` (por año). Los eventos pueden provocar una con `cambiar_ciclo('id')`, y leer la fase actual con `mundo.ciclo`.
- Al empezar una fase: el jugador que vive ahí lo lee en su diario (`diario.` + id, texto obligatorio); si tiene `inflacion`, el país pasa a ese régimen; si tiene `golpe_fondos`, los fondos de pensión de todos los que viven ahí cambian de una vez (-0.2 = caen 20 %), y los fondos de renta fija del ahorro, su `parte_golpe` de eso.
- Los efectos en el empleo los ponen los eventos del país, con condiciones sobre `mundo.ciclo` (por ejemplo, despidos solo en recesión o crisis).
- Con `quiebras` (opcional, por defecto 1), la fase multiplica las quiebras de empresas del país (2 = el doble que en un año normal).
- Con `contratacion` (opcional, por defecto 1), la fase multiplica las llamadas a entrevista de quienes buscan trabajo (0.6 = 40 % menos).
- Con `renovacion` (opcional, por defecto 1), la fase multiplica la probabilidad de que te renueven un plazo fijo al vencer (ver `economia.contratos`).
- Opcional: un país sin `ciclo` no tiene crisis.

#### Deudas (`economia.deudas`)

```json
"deudas": {
  "meses_para_moroso": 3,
  "meses_prescripcion": 60,
  "repactar_con_trabajo": true,
  "tipos": [
    { "id": "deuda.chile.cae", "tasa_anual": 0.02, "cuotas": 180, "reajustable": true, "entrega_dinero": false, "se_extingue_al_morir": true,
      "condicion_pago": "jugador.estudia == nada" },
    { "id": "deuda.chile.consumo", "tasa_anual": 0.3, "cuotas": 36, "cuotas_repactacion": 48, "meses_para_castigo": 6 }
  ]
}
```

- Un evento endeuda con `jugador.endeudarse('tipo', monto)` (monto en dinero de los paquetes). Si ya tiene una deuda de ese tipo, se suma a ella y vuelve a tener todas las `cuotas`.
- `entrega_dinero` (por defecto `true`): el monto llega a su saldo. El crédito universitario paga directo a la institución (`false`).
- Al empezar cada mes, después de los gastos: si es `reajustable`, la deuda sube con la inflación (como lo que está en UF); si no, la inflación la achica. Luego suma su interés (`tasa_anual`; si es reajustable, es por sobre la inflación).
- Si se cumple `condicion_pago` (o si no la tiene), se cobra la cuota fija que paga la deuda en las cuotas que quedan. Sin dinero suficiente, la cuota queda impaga.
- Con `meses_para_moroso` meses seguidos sin pagar alguna cuota, queda en el registro de morosos (`jugador.moroso`); sale al ponerse al día con todas. Con `meses_prescripcion` (opcional) meses seguidos sin pagar, la deuda prescribe y se borra (diario `diario.deudas.prescrita`).
- El `id` empieza con `deuda.` y es la clave de su nombre en `lang/`. Todo país debe tener los tipos que usan los eventos.
- `se_paga_con_el_saldo: true` (línea de crédito, sobregiro): cada mes se lleva todo el dinero que haya, hasta lo que se debe. Si no alcanza al pago mínimo, igual queda atrasada.
- Deudas rotativas (tarjetas): con `pago_minimo` (por ejemplo `0.05`), cada mes se cobra esa parte de lo que se debe, al menos `pago_minimo_monto` (en dinero de los paquetes), en vez de cuotas fijas.
- Con `cuotas_repactacion`, una deuda atrasada se puede repactar con `jugador.repactar()`: queda al día en esas cuotas nuevas y, al mes siguiente, sale del registro de morosos. `jugador.puede_repactar` dice si tiene alguna. Con `repactar_con_trabajo: true` (en `deudas`), solo se puede repactar teniendo trabajo: el banco pide liquidaciones o boletas.
- Con `meses_para_castigo` (opcional, por tipo), tras esos meses seguidos sin pagar el banco castiga la deuda: la da por perdida y deja de sumarle intereses y reajustes (diario `diario.deudas.castigada`). Se sigue debiendo, sigue en el registro de morosos y puede prescribir. Si es la deuda que cubre lo que falta a fin de mes (la línea de crédito), el banco la cierra: lo que falte queda sin pagar. Si se vuelve a pagar una cuota o se repacta, vuelve a sumar intereses.
- Textos obligatorios del diario: `diario.deudas.pagada`, `diario.deudas.moroso`, `diario.deudas.fuera_registro`, `diario.deudas.prescrita` y `diario.deudas.castigada`.

#### Empresas (`economia.empresas`)

```json
"empresas": {
  "misma_empresa": 0.5,
  "tamanos": [
    { "id": "empresa.tamano.micro", "peso": 0.15, "sueldo_relativo": 0.75, "cargo_maximo": 2, "quiebra_anual": 0.1, "crece_anual": 0.04 },
    { "id": "empresa.tamano.grande", "peso": 0.5, "sueldo_relativo": 1.15, "quiebra_anual": 0.015, "achica_anual": 0.02 }
  ]
}
```

- Quien entra a trabajar en su carrera (`jugador.trabajar_en`) llega a una empresa de esa carrera. El tamaño sale al azar según `peso` (la parte de los trabajadores que trabaja en ese tamaño). Con `misma_empresa` de probabilidad llega a una empresa donde ya trabaja otro personaje, del mismo tamaño y carrera; si no, a una nueva, con un nombre de `nombres_empresa` de la carrera.
- Los tamaños van del más chico al más grande. `sueldo_relativo` multiplica el sueldo del cargo. `cargo_maximo` es el cargo más alto que existe en ese tamaño, contado desde el inicial (0 = solo el inicial). Sin él no hay tope. Quien llega con más experiencia entra en el cargo más alto que existe, y no puede ascender más allá.
- Una vez al año, cada empresa donde trabaja alguien puede quebrar (`quiebra_anual`, por la fase del ciclo), o si no crecer al tamaño siguiente (`crece_anual`) o achicarse al anterior (`achica_anual`).
- Si quiebra la empresa del jugador, el tiempo se detiene y `jugador.empresa_quebro` queda verdadero hasta que un evento del país le quite el trabajo (en Chile, `evento.empresa.quiebra`). Si el país no tiene ese evento, lo pierde al año siguiente. Los demás personajes lo pierden de una vez.
- El `id` empieza con `empresa.tamano.` y es la clave de su texto. Textos obligatorios del diario: `diario.empresa.quiebra`, `diario.empresa.crece` y `diario.empresa.achica`.
- Opcional: en un país sin `empresas`, los trabajos no tienen empresa (sin tope de cargo ni sueldo por tamaño).

#### Búsqueda de trabajo (`economia.busqueda_trabajo`)

Ningún trabajo con contrato llega solo: el jugador lo busca. Primero dice qué busca (en su carrera, con `jugador.postular_en('área')`, o `postular_en('cualquier_trabajo')`) y después cómo (`jugador.buscar_trabajo('forma')`). Cada semana manda postulaciones y puede llegar una llamada a entrevista; en la entrevista elige cómo ir (`jugador.dar_entrevista(puntos)`) y, si queda, recibe una oferta que acepta, negocia o rechaza.

```json
"busqueda_trabajo": {
  "formas": [
    { "id": "busqueda.forma.portales", "postulaciones_semana": 10, "entrevista_semanal": 0.08, "exito_extra": -0.08 },
    { "id": "busqueda.forma.contactos", "postulaciones_semana": 1, "entrevista_semanal": 0.08, "exito_extra": 0.2, "necesita_contacto": true }
  ],
  "exito_entrevista": 0.35,
  "factor_por_ano_experiencia": 0.05, "tope_experiencia": 1.5,
  "factor_titulo": 1.2,
  "edad_dificil": 50, "factor_edad": 0.65, "edad_muy_dificil": 65, "factor_edad_muy_dificil": 0.3,
  "semanas_cesantia_larga": 52, "factor_cesantia_larga": 0.7,
  "meses_para_sueldo_tipico": 12,
  "carino_contacto": 50,
  "negociacion": { "mejora": 0.08, "prob_mejora": 0.4, "prob_retiro": 0.1 }
}
```

- **Formas de buscar** (`formas`): cada país trae las suyas (en Chile también la OMIL de la municipalidad). El `id` empieza con `busqueda.forma.` y es la clave de su texto. `entrevista_semanal` es la probabilidad de que lo llamen cada semana; `exito_extra` suma o resta a la probabilidad de quedar después de la entrevista (postular a todo da más llamadas pero peores; una recomendación ayuda mucho). Con `necesita_contacto`, solo se puede si tiene una amistad o un colega de 18 a 70 años que le tenga al menos `carino_contacto` de cariño: esa persona queda como `jugador.contacto`.
- **Lo que cambia la llamada:** cada año cotizado suma `factor_por_ano_experiencia` (hasta `tope_experiencia`), un título multiplica por `factor_titulo`, postular en el área de tu electivo de especialidad por `factor_electivo` (D5a4), desde `edad_dificil` años por `factor_edad` (y desde `edad_muy_dificil` además por `factor_edad_muy_dificil`: pasada la edad de jubilar casi nadie contrata con contrato), después de `semanas_cesantia_larga` buscando por `factor_cesantia_larga`, y la fase del ciclo por su `contratacion`.
- **La entrevista:** quedar es `exito_entrevista` + `exito_extra` + los puntos de la opción (10 = 10 % más) + un poco por la extraversión, entre 5 % y 95 %. Si no queda, lo anota en el diario (`diario.busqueda.rechazo`).
- **La oferta:** en su área entra como con `trabajar_en` (empresa, cargo y sueldo), con el contrato que pidió en `postular_en` y la `marca_trabajo` de su carrera. Fuera de su carrera entra con contrato: con el sueldo mínimo si no tiene título y cotizó menos de `meses_para_sueldo_tipico` meses, y si no con lo de `sueldo_titulo()`. Al aceptar pierde la marca `buscando_trabajo`, gana `trabajando` y se anota `diario.busqueda.nuevo_trabajo`.
- **Negociar** (`negociacion`): con `prob_mejora` le suben el sueldo de la oferta en `mejora`; con `prob_retiro` la retiran (`diario.busqueda.oferta_retirada`) y sigue buscando; si no, la mantienen igual.
- La búsqueda dura mientras tenga la marca `buscando_trabajo`; al quitarla se borra sola.
- Textos obligatorios: el de cada forma y los cuatro del diario (`diario.busqueda.llamado` se anota cuando lo llaman a entrevista). Opcional: un país sin `busqueda_trabajo` no tiene formas de buscar (nadie consigue trabajo buscando).
- **El portal de empleo** (`portal`, D15-3d): la app del celular donde se ven los avisos y se postula a cada uno (Vacante en Chile, Laburo en Argentina; el nombre va en lang/ con la clave de `app`, y la variante del país lo cambia). Aparece en el celular mientras tienes la marca `buscando_trabajo`.
  ```json
  "portal": { "app": "app.vacante", "marca": "vacante", "forma": "busqueda.forma.portales", "avisos_semana": 12, "sin_carrera": 0.3, "cargos": [0.6, 0.3, 0.1], "edad_minima": 18, "factor_sin_experiencia": 0.25, "llamado_al_minuto": 0.3, "semanas_llamado": 3, "descarte_con_aviso": 0.4, "semanas_descarte": 4, "semanas_sin_respuesta": 6 }
  ```
  Cada semana salen `avisos_semana` avisos, siempre iguales para la misma partida y semana: una parte (`sin_carrera`) de las `empresas` del país con el sueldo mínimo, y el resto de un área de una carrera u oficio con una de sus `nombres_empresa`. La altura del cargo sale de `cargos` (el primero es el de entrada, el segundo el siguiente de la escalera…) y la experiencia que pide es la suma de los `meses_minimos` hasta ese cargo. El sueldo del aviso es el del cargo (el sueldo base del oficio, o lo típico del país por el mejor título de la carrera) y es el que paga la empresa si te contrata. Cada aviso dice si cumples: sin la `edad_minima`, sin el título de la carrera o sin los `requisitos` del área no te llaman (el texto de lo que pide el área va en `<área>.requisitos`); sin la experiencia te llaman por `factor_sin_experiencia`. Por postulación, la probabilidad de que te llamen es la semanal de la `forma` repartida entre sus `postulaciones_semana` (que también son el tope de postulaciones por semana), así que postular a mano no da más llamados que buscar a ciegas; quien postula en el portal ya no manda postulaciones a ciegas. De los llamados, `llamado_al_minuto` llegan al postular y el resto en hasta `semanas_llamado`; de los que no, `descarte_con_aviso` llegan como correo (`diario.vacante.descartada` → `correo.vacante.descartada`) en hasta `semanas_descarte`, y el resto queda "sin respuesta" a las `semanas_sin_respuesta`. Las cifras de reparto son estimadas. **Llamadas (D15-3e):** si tienes celular, un llamado es una llamada de verdad (`JobCallRules`): suena el celular (el momento `evento.busqueda.llamada`, que reemplaza al de la entrevista) y quien llama (de selección de la empresa, con nombre del país) te hace tres preguntas de `llamadas/` (ver "Llamadas del celular"). Si te va bien, la oferta y lo de pedir más sueldo siguen en la misma llamada (los momentos de oferta de siempre, con el tiempo parado). Si cortas, queda perdida: llega un correo y puedes devolverla desde la app Llamadas hasta `semanas_para_devolver` semanas después (por defecto 1: esa semana y la siguiente); si no, la empresa sigue con otra persona (`diario.busqueda.llamada_vencida` → correo). Sin celular, el llamado llega por correo como antes.

  `marca` dice cómo se ve la app en el país (sus colores, letras y forma están en `Theme.cs` de Unity con ese nombre): `"vacante"` en Chile y `"laburo"` en Argentina. Junto a `empresas`, `iconos_empresas` da el ícono (un emoji) de cada empresa general por su id (`"empresa.general.supermercados_andinos": "🛒"`).
- **El ícono de cada trabajo** (`icono`, D15-3d): cada `career.json` (carrera u oficio) trae su emoji en `"icono"` y cada área puede traer el suyo (si no, usa el de su carrera). Se ve en el portal de empleo para reconocer la pega de un vistazo. La imagen de cada emoji va en `unity/Assets/MistakesLife/Resources/Iconos/<códigos>.png` (Twemoji, CC-BY 4.0; el nombre son los códigos en hexadecimal sin el FE0F, por ejemplo `1f4bb.png` para 💻); la prueba `TodaCarreraOficioYEmpresaDelPortal_TieneUnIconoConSuImagen` avisa si falta. El nombre corto de cada rubro en el portal va en `ui.vacante.rubro.<carrera>` (por país: "Software" en Chile, "Sistemas" en Argentina).

#### Vacaciones legales (`economia.vacaciones`, rediseño R6c)

Quien trabaja con contrato gana sus días de vacaciones mes a mes (`sistema.vacaciones`, después de los sueldos) y los toma cuando quiere, con el botón "Tomar tus vacaciones" del equipo (un momento `a_pedido`). Si se va sin tomarlos, se le pagan con `jugador.cobrar_vacaciones()`.

```json
"vacaciones": {
  "tramos": [{ "desde_anos": 0, "dias": 15 }],
  "unidad": "habiles",
  "progresivo_desde_anos": 10, "progresivo_cada_anos": 3, "progresivo_maximo_anos_anteriores": 10,
  "acumula_maximo_anos": 2,
  "se_pagan_al_salir": true,
  "divisor_dia": 30,
  "dias_pagados_por_dia": 1.4
}
```

- `tramos`: días al año según los años con el mismo empleador (Argentina: 14, 21, 28 y 35 desde los 0, 5, 10 y 20 años). El primero parte en 0.
- `unidad`: `habiles` o `corridos` (solo cambia el texto de la pantalla).
- Feriado progresivo (opcional): con `progresivo_desde_anos` años trabajados en total, un día más por cada `progresivo_cada_anos` años nuevos; de empleadores anteriores cuentan hasta `progresivo_maximo_anos_anteriores` (salen de los meses cotizados).
- `acumula_maximo_anos`: cuántos años de días se pueden juntar; lo que pasa de ahí se pierde.
- Al salir se paga cada día ganado como `dias_pagados_por_dia` días de sueldo, y un día de sueldo es el sueldo mensual / `divisor_dia` (Argentina: 25 y 1).
- Opcional: en un país sin `vacaciones`, nadie gana días.

#### Contratos a plazo fijo (`economia.contratos`, paso 1b de "el jugador decide")

Al entrar a un trabajo con contrato, `sistema.contratos` decide una sola vez si es indefinido o a plazo fijo (solo para el jugador). Al empezar cada mes revisa si el plazo fijo venció: te renuevan o no según tu desempeño y la fase de la economía, y deja una marca que leen los momentos de `empleo.json` (`contrato.renovado`, `contrato.indefinido` o `contrato.no_renovado`). Un mes antes, `jugador.meses_para_fin_contrato == 1` abre el aviso.

```json
"contratos": {
  "edad_joven": 25,
  "proporcion_plazo_fijo_joven": 0.85,
  "proporcion_plazo_fijo": 0.15,
  "meses": [3, 6, 6, 12],
  "meses_joven": [3, 3, 6],
  "renovaciones_maximas": 1,
  "renovar": [
    { "desempeno_menor_a": 45, "probabilidad": 0.2 },
    { "desempeno_menor_a": 75, "probabilidad": 0.4 },
    { "probabilidad": 0.8 }
  ]
}
```

- `proporcion_plazo_fijo_joven` (antes de `edad_joven`) y `proporcion_plazo_fijo`: qué parte de los contratos nuevos son a plazo fijo.
- `meses`: los largos posibles; se elige uno al azar al firmar y en cada renovación (repetir un número lo hace más común). `meses_joven` (opcional): los de antes de `edad_joven`, que suelen ser más cortos.
- `renovaciones_maximas`: cuántas renovaciones a plazo fijo deja la ley; la siguiente ya es indefinido (Chile: 1, art. 159 N° 4).
- `renovar`: tramos por desempeño; vale el primero cuyo `desempeno_menor_a` sea mayor que tu desempeño, y el último va sin él. La fase del ciclo la multiplica por su `renovacion`.
- Una carrera con `"contrato_por_obra": true` (el maestro) termina sus contratos con sus propios momentos y no lleva plazo fijo.
- Opcional: en un país sin `contratos`, todo contrato es indefinido.

#### Negocios entre socios (`economia.negocios`, rediseño R6d2)

Un negocio chico con una persona de tu vida (`jugador.abrir_negocio(aporte, 'formal' | 'informal')`). Cada mes (`sistema.negocios`, después de los sueldos) a cada socio le toca su parte de la ganancia, o el negocio cierra.

```json
"negocios": { "ganancia_formal": 3.7, "ganancia_informal": 0.92, "variacion": 1.47, "cierre_primer_ano": 0.152, "cierre_anual": 0.137 }
```

- `ganancia_formal` y `ganancia_informal`: lo que gana al mes **cada socio** de un negocio típico, en sueldos mínimos (en Chile, la Encuesta de Microemprendimiento del INE). Se multiplica por lo bien que lo llevan los dos (su responsabilidad, de 0,5 a 1,5), por la economía (como en los oficios), por la suerte del negocio y por una variación chica de cada mes.
- `variacion`: qué tan distinto es un negocio de otro (desviación del logaritmo). La suerte se elige al abrir: la mayoría gana menos que el promedio y unos pocos mucho más (con 1,47, el 77 % queda bajo el promedio, como en la encuesta).
- `cierre_primer_ano` y `cierre_anual`: probabilidad de cerrar en el primer año y en cada año siguiente; llevarlo mal la sube hasta 1,5 veces y llevarlo bien la baja a la mitad.
- `impuesto_formal` (opcional): se descuenta de la ganancia formal si la del país está medida antes de impuestos.
- Si quiebra, se anota `diario.negocio.quebro`; lo puesto se pierde. Si el socio muere, cierra. Textos obligatorios del diario: `diario.negocio.abrio`, `diario.negocio.cerro`, `diario.negocio.quebro`.

#### Herencia (`economia.herencia`)

```json
"herencia": { "beneficio_inventario": true, "porciones_pareja": 2 }
```

- Cuando alguien muere, sus bienes son su dinero y lo ahorrado para la pensión. Se restan sus deudas, salvo las de tipos con `"se_extingue_al_morir": true` (en `economia.deudas`), que se borran.
- Heredan los hijos vivos (una parte cada uno) y la pareja (`porciones_pareja` partes). Sin hijos ni pareja, heredan los padres vivos. Sin nadie, se pierde (lo recibe el Estado).
- Si las deudas son más que los bienes: con `beneficio_inventario`, nadie hereda ni paga; si es `false`, cada heredero paga su parte de lo que falta.
- `posesion_efectiva` (opcional): para recibir lo heredado hay que hacer un trámite. Lo que le toca a cada heredero queda en `jugador.herencia_pendiente` (se reajusta con los precios) hasta que un evento lo entregue con `jugador.recibir_herencia()`. Las deudas que se heredan se cobran igual.
- Si falta `herencia`, lo que deja se pierde. Textos obligatorios del diario: `diario.herencia.recibida` y `diario.herencia.deudas`.
- El recuerdo de la familia (idea 13, `Economy.KeepsakeRules`): cuando muere alguien de 50 años o más, el hijo o nieto que más quería se queda con un objeto suyo (`reloj`, `maquina_coser` o `radio`, siempre igual para esa partida y esa persona), anotado en la herencia (`InheritanceRecord.Keepsake`). `jugador.recuerdo_heredado` da el más nuevo (o `nada`), y la pieza lo muestra: `escena.casa.recuerdo_herencia` (el reloj de pared), `escena.casa.maquina_coser` (máquina a pedal) y `escena.casa.radio_antigua` (radio sobre su mesita), los tres junto al muro del costado.
- Tu testamento (idea 18, `Economy.WillRules`): desde los 18 años el jugador elige a quién va su libre disposición (`economia.herencia.libre_disposicion`; cualquier persona, también fuera de la familia, o una de las `testamento.fundaciones` del país) y, donde existe, la cuarta de mejoras (`mejoras`; solo hijos, nietos o la pareja que hereda). `WillRules.Preview` dice cuánto recibiría cada uno si muriera hoy. `WillRules.Prepare` deja el borrador (`Character.WillDraft`) para la semana siguiente; el momento con `"fecha": "testamento"` lo firma: `evento.testamento.notaria` (`lugar.notaria`) o `evento.testamento.olografo` (`lugar.casa`, forma con `"en_casa": true`). `jugador.testamento_forma` da la forma del borrador (o `nada`), `jugador.tiene_testamento` si ya firmó; `jugador.firmar_testamento()` paga el `costo` de la forma (`testamento.formas`) y lo guarda en `Character.Will` (diario `diario.testamento.firmado`, movimiento `movimiento.testamento`); `jugador.postergar_testamento()` descarta el borrador. Al morir, `InheritanceSettlement` reparte según el testamento (`WillRules.Distribute`); si quien eligió murió antes, esa parte vuelve a la ley; sin herederos por ley, quien eligió recibe todo. La herencia anota el testamento (`InheritanceRecord.Will`) y lo de la fundación (`FoundationShare`). Si un testamento te eligió, quienes heredaron contigo y recibieron menos pueden escribirte por Mensajito durante 8 semanas (remitente `fuera_testamento`, `chat.fuera_testamento.reclamo`); `jugador.compartir_herencia(persona)` le da la mitad de la diferencia (para quedar iguales, hasta lo que tengas; movimiento `movimiento.herencia_compartida`) y solo se puede una vez por herencia.
- La casa en comunidad (F2c-3, `Economy.InheritedHomeRules`): si el jugador adulto hereda parte de una casa junto con otro heredero adulto, esa parte no se entrega como plata: queda en `Character.InheritedHomeShare` con la marca `herencia.casa_por_decidir`. El momento `evento.herencia.notaria` (`"con": "coheredero"`, el otro heredero que recibió más; `lugar.notaria`) la decide con `jugador.decidir_casa_heredada('conservar' | 'vender' | 'vender_parte')`: vender o vender tu parte te paga tu parte a precios de hoy; conservarla la deja como casa, y al morir pasa a tu herencia. Diario `diario.herencia.casa.<decisión>`. No venderla planta `semilla.herencia.roce` con quien quería vender (vuelve en `evento.herencia.roce`).

### Vida previa (campo `vida_previa` de country.json)

En el legado, el jugador puede seguir con un hijo que ya es adulto y que nadie jugó. Para que no le aparezcan los eventos del colegio a los 40 años, el país dice qué marcas se dan por hechas desde cada edad:

```json
"vida_previa": [
  { "edad": 18, "marcas": ["egresado_media", "decidio_futuro"] }
]
```

Al seguir con el hijo, recibe las marcas de todas las filas con `edad` menor o igual a la suya. Una fila puede traer `"vivienda": "vivienda.departamento"`: el hijo ya arrienda eso, con un contrato al precio de hoy de su comuna y sin volver a pagar la garantía.

### Familia no jugada (campo `familia_no_jugada` de country.json)

Los descendientes del linaje que nadie juega (hijos, nietos y bisnietos de los jugadores) también forman pareja, tienen hijos y se separan, para que el heredero llegue con su propia familia. Todas son probabilidades por año:

```json
"familia_no_jugada": { "pareja_anual": 0.15, "hijo_anual": 0.07, "separacion_anual": 0.03, "adopcion_anual": 0.03,
                       "edad_pareja_min": 18, "edad_fertil_max": 44, "max_hijos": 3 }
```

- `hijo_anual` vale solo si la pareja es de mujer y hombre (por sexo al nacer), si la mujer tiene `edad_fertil_max` años o menos, y si tiene menos de `max_hijos` hijos vivos.
- `adopcion_anual` vale para parejas del mismo sexo (hasta los 50 años y con menos de `max_hijos` hijos vivos). Pon 0 si la ley del país no permite que adopten.
- Cuando a un hijo del jugador le nace un hijo, el jugador escribe `diario.nace_nieta` o `diario.nace_nieto`.
- Si falta el campo, los parientes no forman familia.

### Familia al nacer (campo `familia_al_nacer` de country.json)

Con quién nace el jugador y cuántos hermanos mayores tiene, con los datos reales del país (fuentes en el SOURCES.md del país). Lo decide `Life/BirthFamilyRules.cs` al crear la vida:

```json
"familia_al_nacer": { "con_quien": { "ambos": 8100, "solo_mama": 1800, "solo_papa": 30, "familia": 50, "residencia": 20 },
                      "papa_no_reconoce": 0.61, "con_abuelos": 0.23, "hermanos_mayores": [45, 33, 14, 8],
                      "anos_entre_hermanos_min": 2, "anos_entre_hermanos_max": 6 }
```

- `con_quien`: pesos (por ejemplo, por cada diez mil nacimientos). `ambos` = mamá y papá juntos (son pareja); `solo_mama` y `solo_papa` = vive con uno (queda en "con quién vive", como tras una separación); `familia` = lo cría su abuela, la mamá de su mamá (familia de acogida); `residencia` = vive en una residencia del Estado.
- `papa_no_reconoce`: de quienes nacen sin su papá en la casa, qué parte no tiene papá reconocido: el papá no existe en el mundo y lleva los apellidos de su mamá.
- `con_abuelos`: de quienes viven con su mamá o su papá, qué parte vive en la casa de sus abuelos (allegados). Se crean los papás de quien lo cría.
- `hermanos_mayores`: pesos de tener 0, 1, 2, 3... hermanos mayores (hijos de la misma mamá y del mismo papá, si se conoce). Nacen cada `anos_entre_hermanos_min` a `_max` años, nunca antes de que su mamá tuviera `edad_madre_min`.
- En las condiciones, `jugador.crianza` vale `"padres"`, `"con_abuelos"`, `"familia"` o `"residencia"`.
- Si falta el campo, se nace con mamá y papá juntos, sin hermanos.
- La familia cambia con los años: el momento `evento.<pais>.familia.separacion_papas` separa a tus papás mientras eres menor (`jugador.padres_juntos`), con quién te quedas según la tendencia real (mamá, papá o cuidado compartido), y queda en el capítulo y en Mensajito.
- Después llegan más cambios (familias F2b): `evento.<pais>.familia.nuevo_hermano` (tu mamá tiene una guagua con tu papá o con su pareja nueva), `pareja_mama` y `pareja_papa` (te presentan a su pareja nueva: padrastro o madrastra), `hermano_papa` (un medio hermano por parte de tu papá) y `sin_papas` (si mueren los dos, o el único que tenías, una jueza decide si te vas con tus abuelos o a una residencia).
- La pensión de alimentos (familias F2d): `evento.<pais>.familia.pension_fijada` (vives solo con tu mamá y el tribunal fija la pensión de tu papá; marca `pension_alimentos`) y `pension_no_llego` (un mes no llega, con el Registro de Deudores de cada país y el mensaje de tu papá).
- Hermanastros (familias F2e): al usar `nueva_pareja()`, esa pareja trae hijos de antes con la probabilidad `pareja_con_hijos` de `familia_al_nacer` (y cuántos con los pesos de `hijos_de_la_pareja`, el primero es 1). Salen en Tu gente como hermanastro o hermanastra, y el momento `evento.<pais>.familia.hermanastros` es el primer almuerzo juntos.
- De rivales a aliados (familias F4c-1, idea 33, `Life/SiblingRules.cs`): el rol `hermano` (en momentos y en Mensajito) son tus hermanos, medio hermanos y hermanastros vivos. `persona.hito_hermano` dice en qué punto están: `'compiten'` (te tiene rencor 30 o más), `'aliados'` (cariño 70 y confianza 60 o más, rencor 15 o menos) o `'se_toleran'` (el resto); con alguien que no es tu hermano es `nada`. Mira lo que tu hermano siente por ti, que es lo que mueven `persona.carino`, `persona.confianza` y `persona.rencor`, así que cambia solo con lo que viven juntos; los cortes son una decisión de diseño (estimación, sin fuente). `persona.vive_bajo_tu_techo` dice si vive en tu misma casa (`Life.HouseholdRules`) y `persona.es_hermanastro` si es hijo de la pareja de tu mamá o tu papá. Los momentos están en `packs/base/events/hermanos.json`: el cuaderno rayado (compiten o se toleran, en tu pieza), las cartas de la tele y del secreto, y "te cubre" (aliados: en la casa te cubre cuando llegas tarde; te escribe por Mensajito `chat.hermano.aliados`). Sus probabilidades son estimaciones de diseño. El árbol de Tu familia muestra el punto bajo cada hermano (`FamilyNodeView.Stage`).
- Tu pieza (familias F4c-4, boceto 5, `Life/RoomRules.cs`): la casa de tu familia es la vivienda de las familias de tu comuna según el nivel del hogar (`FamilyHomeFor`), con sus dormitorios de `economia.vivienda.tipos` del país. Primero los grandes toman pieza (una por pareja y una por cada otro adulto); las que quedan se reparten entre tú y tus hermanos que viven contigo, de menor a mayor en grupos seguidos por edad; si queda una o ninguna, duermen todos juntos. Este reparto es una decisión de diseño (estimación, sin fuente). `jugador.comparte_pieza` dice si duermes con algún hermano y `persona.comparte_pieza_contigo` si esa persona duerme contigo. El objeto `escena.casa.camarote` (Blender, sobre `ancla.cama`) sale entre los 4 y los 17 si compartes pieza, y el cuaderno rayado de `hermanos.json` ahora pasa solo con quien duerme contigo. Si ya vives por tu cuenta, no hay casa de tu familia y no compartes pieza. Tu familia muestra la puerta "Tu pieza" (`LifePresenter.FamilyRoom()`, `SharedRoomView`) con la foto en 3D, quién duerme dónde, la casa con sus dormitorios y lo que pueden hacer este mes.

### Diversidad (campo `diversidad` de country.json)

En qué proporción nace cada orientación sexual e identidad de género en el país, según encuestas. Son pesos (por cada mil personas):

```json
"diversidad": {
  "orientaciones": { "heterosexual": 910, "homosexual": 30, "bisexual": 50, "asexual": 10 },
  "identidades": { "cis": 970, "trans": 10, "no_binario": 20 }
}
```

- Todo es **oculto**, como la personalidad: el personaje lo va descubriendo con lo que vive.
- `cis` siente el género de su sexo al nacer; `trans` siente el otro; `no_binario`, ninguno de los dos.
- La pareja que forma un personaje es del género que le atrae según su orientación y el género que **siente**. Una persona bisexual tiene pareja de otro género el 88 % de las veces (Pew Research, 2019).
- Los padres del primer jugador son heterosexuales o bisexuales, y las parejas nuevas tienen una orientación que calza con la persona.
- Si falta el campo, todos nacen heterosexuales y con el género de su sexo.

### Caras de la gente (campo `rostros` de country.json)

Cómo son las caras de la gente del país, por cada cien personas. Solo se usa para quienes no tienen papás en el juego: todos los demás heredan su cara de sus papás (ver "La gente y su cara" en `docs/diseno-juego.md`).

```json
"rostros": { "piel": [10, 30, 35, 20, 4, 1], "ojos": [60, 25, 8, 7], "pelo": [40, 40, 13, 6, 1], "miopes_por_mil": 250 }
```

- `piel`: seis tonos, de muy claro a muy oscuro (los de la pieza de piel de Blender).
- `ojos`: café oscuro, café claro, verdes y azules. Es lo que **se ve**. El núcleo calcula cuántos traen cada color escondido, para que al heredar salgan esos porcentajes.
- `pelo`: negro, castaño oscuro, castaño, rubio y colorín.
- `miopes_por_mil`: cuántos adultos de cada mil usan lentes desde chicos o jóvenes. Con papás miopes es más común.
- Si falta el campo, todo sale parejo.

## Legado

Cuando el jugador muere, puede seguir con uno de sus hijos vivos, en el mismo mundo:

- Las semillas con `"heredable": true` pasan al hijo; las demás siguen vivas en el mundo a través de sus testigos.
- El hijo recibe la vida previa de su país y escribe en su diario `diario.muerte_madre` o `diario.muerte_padre`, y luego `diario.legado`.
- Si no quedan hijos vivos, la partida termina.

## Volver al pasado

Textos obligatorios del núcleo en `packs/base/lang/es.json`: `diario.intuicion` (al volver al pasado), `diario.intuicion_decision` (al volver antes de una decisión que ya se había tomado) y el nombre de cada etapa de la vida: `etapa_vida.infancia`, `etapa_vida.ninez`, `etapa_vida.adolescencia`, `etapa_vida.juventud`, `etapa_vida.adultez`, `etapa_vida.madurez` y `etapa_vida.vejez`. Las fotos antes de decidir se sacan en los eventos con `"dia_clave": true`.

## Carrera (career.json)

Cada paquete de carrera tiene un `career.json` con sus **niveles de estudio**. El país no necesita conocer las carreras: un evento con `"opciones_carreras": true` (en Chile, `evento.elegir_carrera`, `evento.estudios.nueva_carrera` al cambiarse de carrera y `evento.estudios.volver_a_estudiar` de adulto) recibe una opción por cada nivel de cada carrera cargada.

```json
{
  "id": "carrera.software",
  "lugar_de_trabajo": "lugar_trabajo.oficina_abierta",
  "niveles": [
    { "id": "carrera.software.nivel.analista_programador", "institucion": "instituto", "semestres": 5,
      "condiciones": "jugador.pais == 'pais.chile'" },
    { "id": "carrera.software.nivel.ingenieria_civil_computacion", "institucion": "universidad", "semestres": 11,
      "condiciones": "jugador.pais == 'pais.chile' && jugador.tiene('puede_universidad')" }
  ]
}
```

| Campo | Qué es |
|---|---|
| `id` | Empieza con `carrera.`; es también la clave de su nombre en `lang/` |
| `lugar_de_trabajo` | Opcional. Cómo se dibuja donde trabaja quien tiene el título: `lugar_trabajo.oficina_abierta` (mesas compartidas con pantallas), `lugar_trabajo.oficina_cubiculos` (cubículos y archivadores), `lugar_trabajo.consulta` (sillones frente a frente), `lugar_trabajo.tienda` (vitrina, percheros y caja), `lugar_trabajo.restoran` (barra y mesas puestas) o `lugar_trabajo.obra` (andamio, betonera y ladrillos). Sin él, una oficina común. Un tipo nuevo hay que dibujarlo en Unity |
| `contrato_por_obra` | Opcional. `true` si sus contratos son por obra y los terminan sus propios momentos (el maestro): no lleva el plazo fijo del país |
| `marca_trabajo` | Opcional. Marca que recibe quien entra a trabajar en esta carrera al aceptar una oferta (por ejemplo `trabaja_software`), para los eventos de la carrera |
| `nombres_empresa` | Opcional. Claves de texto (empiezan con `empresa.`) para los nombres de las empresas de esta carrera. Cada empresa nueva toma uno que no use otra empresa abierta. Ver `economia.empresas` en country.json |
| `niveles[].id` | Empieza con el id de la carrera + `.nivel.`. Su texto es la opción ("Analista programador en un instituto…") y `<id>.titulo` el nombre del título |
| `niveles[].institucion` | `cft`, `instituto` o `universidad` |
| `niveles[].semestres` | Duración formal del plan. El núcleo suma un semestre aprobado cada 26 semanas de estudio |
| `niveles[].condiciones` | Quién puede entrar. Opcional |
| `niveles[].tendencia` | Qué tan atractivo es el nivel para quien decide solo (como `tendencia` en las opciones). Opcional |
| `niveles[].sueldo_relativo` | Cuánto gana un titulado de este nivel frente al sueldo típico de su país (`2.0` = el doble). Lo usa `sueldo_titulo()`. Si falta, 1 |
| `ramos` | La malla: los ramos de la carrera por semestre (ver abajo). Si una carrera tiene ramos, cada semestre de cada nivel tiene que tener al menos uno (la carga lo revisa) |

### Ramos y sección (campo `ramos` de career.json, rediseño R5a)

```json
"ramos": [
  { "id": "ramo.software.calculo", "desde": 1, "hasta": 4, "instituciones": ["universidad"] },
  { "id": "ramo.software.programacion", "desde": 1, "hasta": 2, "instituciones": ["universidad", "instituto"] },
  { "id": "ramo.software.memoria", "ultimo": true, "instituciones": ["universidad"] }
]
```

| Campo | Qué es |
|---|---|
| `id` | Empieza con `ramo.`; su texto en `lang/` es el nombre del ramo ("Cálculo") |
| `desde`, `hasta` | En qué semestres del plan se cursa. Con `hasta`, se numera como en la malla: Cálculo I, II, III y IV. Sin `hasta`, solo el semestre `desde` |
| `instituciones` | En qué tipo de institución se cursa (`cft`, `instituto`, `universidad`). Vacío: en todas. Así una carrera puede tener mallas distintas por nivel |
| `ultimo` | En vez de `desde`: el último semestre del nivel, sea cual sea su largo (la memoria, el seminario de título) |

Quien trabaja con contrato o informal tiene un **equipo** (`WorkSystem`): un jefe o una jefa y cinco colegas con nombre, que desde el primer día son colegas tuyos (`vincular('colega')`) y lo siguen siendo cuando dejas el trabajo (pueden recomendarte después). A honorarios se trabaja solo. Cada año alguien se va (`diario.pega.se_fue`, nunca tus amigos), a veces llega alguien (`diario.pega.llego_alguien`) y a veces cambia la jefatura (`diario.pega.jefe_nuevo`). Cada mes el cariño sube un punto, a los dos, con quien ya viviste un momento. Las amistades **no nacen solas** (D4b): cuando hay química (`persona.quiere_amistad`: te quiere 60 o más y tú también, o han vivido 2 momentos juntos), esa persona te invita a algo (`evento.invitacion.pega`, en `packs/base/events/invitaciones.json`), y si aceptas nace la amistad (`diario.pega.amistad`). Lo mismo en el curso y en la sección (`evento.invitacion.colegio` y `evento.invitacion.universidad`). Solo la amistad de la infancia llega sola: hasta los 11 años, con el primero del curso con quien haya química (marca `amistad_infancia`). En las condiciones, `jugador.en_la_pega` dice si trabaja con equipo. Los momentos de todos los trabajos están en `packs/base/events/pega.json`.

Quien estudia tiene una **sección** (`UniversitySystem`): diez compañeros con nombre, de 18 años o algo mayores (algunos vienen de trabajar), y un profe o profesora del semestre. Los momentos pueden ser `con` `companero` o `profe`, como en el colegio. Al cerrar cada semestre se pone nota a cada ramo; dependen de lo mismo que en el colegio, cuestan un poco más y de cuánto se preparó (`jugador.estudiar_semestre(n)` en los momentos). Si queda un ramo rojo, el semestre no cuenta y se vuelve a cursar (`diario.estudios.ramo_reprobado`): no hace falta un evento al azar para reprobar. Cada año llega un profe nuevo, y a veces alguien de la sección no sigue (`diario.seccion.se_fue`): su lugar no siempre se llena, así que la sección se achica con los años (nunca baja de seis con nombre).

Lo que pasa mientras se estudia (ramos, práctica, titulación) va en los eventos del paquete. Al titularse, el evento de la carrera pregunta a qué área postular (`jugador.postular_en('área')`); el trabajo llega después, buscándolo (ver `economia.busqueda_trabajo`). La titulación la decide un evento con `jugador.titularse()`: así cada carrera pone sus requisitos (por ejemplo, la práctica). La duración real suele ser mayor que la formal: los ramos rojos ya la alargan (ver "Ramos y sección"), y un evento también puede restar semestres con `jugador.semestres_aprobados -= 1` (botar un ramo).

### Áreas y cargos (campos `areas` y `cargos` de career.json)

Toda carrera tiene **al menos tres áreas** (regla 3 del diseño; el núcleo rechaza el paquete si tiene menos) y una **escalera de cargos** del inicial a la cima. Un área puede tener su propia escalera (en contabilidad, auditoría llega a socio); si no, usa la de la carrera.

```json
"areas": [
  { "id": "carrera.software.area.desarrollo", "sueldo_relativo": 1.0 },
  { "id": "carrera.software.area.ciberseguridad", "sueldo_relativo": 1.2,
    "requisitos": "jugador.titulado_en('carrera.software.nivel.ingenieria_civil_computacion') || jugador.tiene('certificacion_ciberseguridad')" }
],
"cargos": [
  { "id": "carrera.software.cargo.junior" },
  { "id": "carrera.software.cargo.semi_senior", "sueldo_relativo": 1.3, "meses_minimos": 18, "desempeno_minimo": 50 },
  { "id": "carrera.software.cargo.senior", "sueldo_relativo": 1.7, "meses_minimos": 24, "desempeno_minimo": 55,
    "siguientes": ["carrera.software.cargo.lider_tecnico", "carrera.software.cargo.jefe_de_equipo"] },
  { "id": "carrera.software.cargo.cto", "sueldo_relativo": 3.4, "meses_minimos": 48, "desempeno_minimo": 65, "siguientes": [] }
]
```

| Campo | Qué es |
|---|---|
| `areas[].id` | Empieza con el id de la carrera + `.area.`; es también la clave de su nombre en `lang/` |
| `areas[].requisitos` | Condición extra para trabajar en el área (certificación, diplomado, título universitario). Siempre hace falta, además, un título de esa carrera. Opcional |
| `areas[].sueldo_relativo` | Cuánto paga el área frente al sueldo del título. Si falta, 1 |
| `areas[].cargos` | Escalera propia del área. Opcional |
| `cargos[].id` | Empieza con el id de la carrera + `.cargo.`; también es la clave de su nombre. Cada escalera usa ids propios |
| `cargos[].sueldo_relativo` | Cuánto paga el cargo frente al sueldo del título. Si falta, 1. El sueldo de un cargo es `sueldo_titulo()` × área × cargo |
| `cargos[].meses_minimos` | Meses en el cargo anterior que pide el ascenso a este. Si falta, 0 |
| `cargos[].desempeno_minimo` | Desempeño (0 a 100) que pide el ascenso. Si falta, 50 |
| `cargos[].requisitos` | Otros requisitos del ascenso: formación, personalidad (`jugador.extraversion >= 35`), contactos. Opcional |
| `cargos[].siguientes` | A qué cargos se asciende desde este. Si falta, al siguiente de la lista; `[]` es la cima; dos o más dividen la carrera en caminos (técnico o de gestión). A cada cargo se llega por un solo camino |

Reglas del núcleo, iguales para toda carrera:

- **Dónde se empieza:** quien entra a un área sin experiencia, en el primer cargo. Con experiencia (su cargo actual o el último que tuvo en la carrera, aunque haya perdido el trabajo): en la misma área, en el mismo cargo; en otra área, un cargo más abajo (es el costo de cambiarse).
- **Experiencia y desempeño:** cada mes en el cargo suma un mes de experiencia, y el desempeño se acerca 1 punto a lo que rinde su personalidad (35 + la mitad de su responsabilidad). Los eventos lo suben y lo bajan.
- **Ascender:** se puede cuando cumple los meses, el desempeño y los requisitos de algún cargo siguiente. Lo da un evento (`jugador.ascender()`), así el contenido decide la probabilidad, la crisis económica o si la persona lo rechaza.

Los eventos de ascenso comunes a toda carrera (oferta de ascenso, mala racha, bajar de cargo, despido, cima) están en el paquete del país (`events/ascensos.json`); los de cada área, en su paquete de carrera (`events/areas.json`).

### Tareas del mes (`tareas` de career.json, D5b)

La pega por dentro: cada mes le toca al jugador una tarea real de su cargo (el cierre de mes, el IVA, un bug en producción), sin repetir la del mes pasado. Una sola, para que la pega no se coma los momentos del resto de la vida. Una carrera con tareas trae al menos 3 (y conviene que cada área tenga 6 o más, para que una tarea no vuelva cada dos meses):

```json
"tareas": [
  { "id": "tarea.contabilidad.iva", "condiciones": "(jugador.area == 'carrera.contabilidad.area.general' || jugador.area == 'carrera.contabilidad.area.impuestos')", "dia": 20 },
  { "id": "tarea.contabilidad.renta", "condiciones": "mundo.mes == 4" }
]
```

| Campo | Qué es | Si falta |
|---|---|---|
| `id` | `tarea.<carrera>.<nombre>`; también es la clave de su nombre en la agenda ("Declarar el IVA (F29)") | obligatorio |
| `condiciones` | A quién le puede tocar (su área, el mes del año) | a cualquiera con cargo en la carrera |
| `dia` | El día del mes en que vence de verdad (1 a 28): la tarea vence la semana de ese día | vence un viernes cualquiera del mes |
| `temas` | Los temas de los ramos de la misma carrera (`tema.contabilidad.legislacion_tributaria.4.iva`) cuyas preguntas sirven para resolverla con lo que sabes (D5b2). Entre todos, al menos 3 preguntas | no se puede resolver con preguntas |

Cada tarea se vive en un momento de `events/tareas.json` de la carrera, con `"condiciones": "jugador.tarea_pendiente == 'tarea.contabilidad.iva'"` y `"probabilidad_anual": 1` (pasa la semana en que vence). El texto lleva `{plazo}` ("viernes 20"), así cada mes se lee como otra entrega y no cuenta como repetición. Sus opciones dicen cómo la haces, con `jugador.hacer_tarea('forma')`:

- `calma`: sale bien (+2 en cómo te ve tu jefa); el momento suele restar energía.
- `rapido`: si te la puedes, sale bien (+2); si no, con errores (-3, `diario.tarea.rapido_mal`). La probabilidad es 0,3 más la mitad de tu inteligencia.
- `ayuda`: con un colega (`jugador.colega != nada`) sale bien, pero tu jefa nota que no fue solo tuyo (+1).
- `saber` (D5b2, solo tareas con `temas`; la opción lleva el texto `opcion.tarea.saber` y `"condiciones": "jugador.tarea_con_preguntas"`): la resuelves tú respondiendo 3 preguntas al azar de sus temas, como en una tarde de estudio. En Unity, esa opción abre las preguntas en vez de elegirse al tiro. Tres buenas: +4 (mejor que con calma); dos: +2; una: -1; ninguna: -3 (`diario.tarea.saber_mal`). Si se elige sin responder (el simulador, una regla propia), acierta cada una con 0,35 más un tercio de su inteligencia.
- `dejar`: pasa a la semana siguiente (-1, con `!jugador.tarea_postergada`). Dejarla otra vez es no entregarla (-4, `diario.tarea.no_entregada`), y lo mismo si el mes termina sin hacerla. Una tarea que nunca alcanzó a ser momento no cuenta.

**Cómo te ve tu jefa** es el desempeño (`jugador.desempeno`, de 0 a 100), que se muestra en la pantalla del equipo como barra con una frase (`ui.jefa.vista.0` a `.5`). Con 100, tu jefa te ofrece el ascenso (`evento.pega.jefa_ofrece_ascenso`, si ya se puede); antes lo puedes pedir con el botón "Pedir un ascenso" (`jugador.pedir_ascenso()` o `pedir_ascenso('cargo')` con dos caminos): dice que sí desde un 15 % con el desempeño justo del cargo hasta un 85 % cerca de 100, más si te respeta. En el cargo nuevo la barra vuelve a 60. Las carreras sin tareas (los oficios) siguen con la oferta de ascenso de siempre. En la casa 3D, la agenda de la pega (`escena.casa.agenda_pega`) está en la mesa mientras haya tareas.

### Oficios (bloque `oficio` de career.json, rediseño R6b)

Un **oficio** es una carrera que se trabaja sin título: vendedor de tienda, garzón, maestro de la construcción (`packs/oficios/`). Su id empieza con `oficio.` (no `carrera.`), no tiene `niveles` y cualquiera que cumpla los `requisitos` del área puede entrar (normalmente `jugador.edad >= 18`). Tiene áreas y cargos como cualquier carrera y, además:

```json
"oficio": {
  "sueldo_base": 1.0,
  "sueldo_base_por_pais": { "pais.argentina": 3.0 },
  "pago_variable": "comision",
  "variable_tipico": 0.75,
  "temporada": [0.85, 0.85, 0.95, 0.9, 1.05, 1.0, 0.95, 0.95, 1.05, 0.95, 1.1, 1.45],
  "jefatura": "oficio.vendedor.jefatura"
}
```

| Campo | Qué es |
|---|---|
| `sueldo_base` | El sueldo del primer cargo, en veces el sueldo mínimo del país (en un oficio el título no cuenta). El de cada cargo es este × área × cargo. Si falta, 1 |
| `sueldo_base_por_pais` | El mismo número para un país donde el oficio paga distinto frente a su mínimo (los convenios de Argentina). Opcional |
| `pago_variable` | `comision` o `trato` (entran en la liquidación: son imponibles) o `propina` (la pagan los clientes: no es sueldo, llega directo a su dinero). Opcional |
| `variable_tipico` | Lo variable de un mes en que cumple justo la meta, frente al sueldo (0,75 = tres cuartos del sueldo). Si falta, 0 |
| `temporada` | Cuánto se mueve el trabajo cada mes, de enero a diciembre (diciembre en el comercio, el invierno en la obra). Cambia lo que se gana, no la meta. Opcional |
| `jefatura` | Clave del nombre de la jefatura: sus textos son `<clave>.f` y `<clave>.m` (en la pantalla del equipo: "Jefa de tienda") y `<clave>.momento.f` y `<clave>.momento.m` (en los momentos `con` `jefe`: "tu jefa de tienda, {0},"). Opcional |

Reglas del núcleo (`OccupationSystem`), iguales para todo oficio:

- **La meta del mes:** al empezar cada mes se cierra el mes anterior. Se cumple, en porcentaje, 66 + 0,8 × desempeño (106 % con desempeño 50), más o menos 12 de suerte, por la economía (en una crisis, la mitad de lo que baja la contratación). Un mes de 125 % o más sube el desempeño en 1; uno bajo 85 %, lo baja en 1.
- **Lo variable:** sueldo × `variable_tipico` × cumplimiento × temporada. La comisión y el trato suman al sueldo bruto de la liquidación de ese mes; las propinas llegan a su dinero.
- **Bajo la meta:** el núcleo solo cuenta los meses seguidos bajo la meta (`jugador.meses_bajo_meta`). Los eventos deciden qué pasa (en `packs/base/events/oficios.json`: llamado de atención a los 3 meses, amonestación por escrito 2 meses después y despido 2 meses después de eso), con `jugador.amonestaciones`. Seis meses seguidos cumpliendo dejan atrás una amonestación.
- **Desafío antes de ascender:** un cargo puede pedir en sus `requisitos` una marca de desafío (`jugador.tiene('desafio_vendedor_encargado')`). Un momento la ofrece con `jugador.desafio('desafio_vendedor_encargado')`: si ese mes cierra sobre el 118 % de la meta, gana la marca (`diario.oficio.desafio_logrado`); si no, `diario.oficio.desafio_fallido` y lo puede volver a intentar.
- **Cómo se llega:** cada oficio tiene un evento de aviso ("Se busca vendedor/a") para quien busca trabajo sin título, o con título y más de medio año buscando, que lo hace postular a un área con `jugador.postular_en`.

**Convención entre paquetes:** el país marca `puede_universidad` cuando el jugador cumple lo que su país exige para entrar a la universidad (en Chile, un buen puntaje PAES). Las carreras usan esa marca en vez de conocer la PAES.

## Semilla

```json
{
  "id": "semilla.copio_paes",
  "tipo": "negativa",
  "fuerza": 40,
  "vence_anios": 20,
  "dormir_min_semanas": 0,
  "condiciones": "jugador.tiene('postulando')",
  "heredable": false
}
```

| Campo | Qué es | Por defecto |
|---|---|---|
| `id` | Id estable, empieza con `semilla.` | obligatorio |
| `tipo` | `positiva`, `negativa` o `ambigua` | obligatorio |
| `fuerza` | 0 a 100: qué tan probable es que vuelva | 50 |
| `vence_anios` | Años que puede dormir antes de olvidarse | 20 |
| `dormir_min_semanas` | Semanas mínimas antes de poder despertar | 0 |
| `condiciones` | Qué tiene que pasar para que despierte | siempre |
| `heredable` | Si pasa al hijo cuando el dueño muere | false |

Toda semilla necesita al menos un evento que la use (campo `semilla` del evento); si no, al despertar no pasaría nada y el validador lo avisa.

## Evento

**Dónde va cada evento:** los que le pueden pasar a cualquiera (amigos, pareja, salud, trabajo, ascensos, empresas, jubilación por ley) van en `packs/base/events/`. Los propios de un país (la PAES, la gratuidad, el CAE, un temblor) van en el paquete de ese país, y **solo le pasan a quien vive en ese país**: no hace falta escribir `jugador.pais == ...` en sus condiciones. Los eventos de las carreras le pueden pasar a quien estudia o trabaja en ellas, en cualquier país. Para que un evento común funcione en un país nuevo, ese país debe definir las leyes que el evento usa (`ley(...)`) y marcar los mismos hitos (`decidio_futuro`, `buscando_trabajo`, `trabajando`). Las leyes, deudas, fases del ciclo y regímenes de inflación que nombra un evento de un país solo tienen que existir en ese país; los del paquete base, en todos.

```json
{
  "id": "evento.entrevista_testigo_copia",
  "semilla": "semilla.copio_paes",
  "condiciones": "jugador.edad >= 18",
  "peso": 40,
  "dia_clave": true,
  "unico": false,
  "efectos": [],
  "opciones": [
    { "texto": "opcion.reconocer_error", "efectos": ["jugador.felicidad += 10", "semilla('semilla.copio_paes').cerrar"] },
    { "texto": "opcion.negar", "efectos": ["plantar('semilla.mentira_entrevista')"] }
  ]
}
```

| Campo | Qué es | Por defecto |
|---|---|---|
| `id` | Id estable, empieza con `evento.` | obligatorio |
| `texto` | Clave del texto de la escena | el mismo id |
| `semilla` | Si se pone, el evento **no** pasa al azar: es la escena de esa semilla al despertar | — |
| `condiciones` | Cuándo puede pasar | siempre |
| `peso` | Probabilidad frente a otros eventos posibles | 10 |
| `dia_clave` | Momento clave: al juntar los momentos del período (mes o año), sale primero; sin juntar, detiene el tiempo | false |
| `carta` | Una decisión chica que llega como carta (D15-7, ideas 17 y 32): **no detiene el tiempo**; se junta con las del mes (como mucho 4) y el jugador las responde al cerrar el mes, deslizando la carta (izquierda = 1.ª opción, derecha = 2.ª) o con sus dos botones. Al pie salen puntos con lo que mueve, leídos de los efectos de sus opciones (`jugador.dinero`, `jugador.energia`, `jugador.felicidad`/`estres`, `jugador.salud`, `persona.*`, `jugador.desempeno`, `jugador.inteligencia`), sin decir si sube o baja. Solo en un momento de rutina con dos opciones: sin `dia_clave`, `semilla`, `fecha`, `a_pedido`, `actividad`, `opciones_carreras` ni alguien nuevo, y tiene que mover algo de esa lista. Si la carta ya no corresponde al responderla (murió su persona o dejó de cumplir sus `condiciones`, como perder la pega), se cae sin pasar nada. Las que el jugador deja sin responder al seguir se deciden por costumbre (la `tendencia` de cada opción) | false |
| `viene_de` | La decisión **nace de algo que hiciste en un módulo** (ley de Isaias del 11-12-2026, D15-7 tanda 3): `{"de": ["diario.casa.llaves", "foto.vacaciones"], "desde_meses": 0, "hasta_meses": 2}`. El evento solo puede pasar si entre `desde_meses` y `hasta_meses` atrás pasó alguna de esas fuentes y fue **después de la última vez** que pasó el evento (una carta por cada vez que lo hiciste). Fuentes: una clave del diario (`diario.*`, la línea que dejó lo que hiciste), una foto de Instante subida para todos y sin archivar (`foto.<id>`, con los ids de las fotos del paquete) o `flechazo.match` (un match de Flechazo con el que estás hablando). La carta lleva el sello "Viene de" con lo que lo empezó y su fecha. Si una fuente no existe, el paquete no carga. Por defecto `desde_meses` 0 y `hasta_meses` 24 | — |
| `importante` | Detiene el tiempo también en **Vida ágil** (P4a) aunque no sea `dia_clave`: una decisión de rutina que igual marca la vida (casarse, una oferta de trabajo, un juicio, una estafa, comprar casa). En Vida ágil detienen el tiempo los `dia_clave`, los `unico`, los que despierta una `semilla`, los `a_pedido` y los `importante`; el resto lo decide la costumbre del jugador (`Events.HabitRules`): lo que eligió él mismo la última vez en ese evento o, si nunca le pasó, su `tendencia`. Lo que decide la costumbre queda en el historial marcado y el capítulo del año lo cuenta en "Lo que hiciste por costumbre" | false |
| `tema` | De qué parte de la vida es el momento, para **"Qué te detiene el tiempo"** en Configuración: `"trabajo"`, `"plata"`, `"salud"`, `"amor"`, `"familia"`, `"estudios"` o `"gente"`. Si el jugador apaga esa parte, los momentos de rutina de ella los decide la costumbre (en las dos formas de vivir) y llegan igual al diario; los momentos clave (`dia_clave`, `unico`, de `semilla`, `a_pedido`) detienen siempre. Sin `tema`, el juego lo deduce de `con`, del id y del `lugar` (`Events.MomentTopics`); úsalo solo si lo deducido está mal | deducido |
| `dificil` | Si el momento es difícil de vivir: `"muerte"`, `"violencia"`, `"salud"` o `"salud_mental"` (una muerte, un asalto, un diagnóstico grave, una depresión). Con **"Momentos difíciles"** encendido en Configuración, antes del momento sale un aviso de qué habla y, con `"muerte"` o `"salud_mental"`, la línea de ayuda real del país (`ui.ayuda.linea.<país>` en el idioma del paquete del país). Solo cambia cómo se muestra, nunca lo que pasa | — |
| `nace_de` | De dónde nace un momento que **llega solo**, sin que el jugador lo pida (regla de Isaias del 21-12-2026: el juego es un simulador, pero lo simula el jugador): `"mundo"` (le pasa igual a todo el país o lo decide otra persona: la ley, la economía, una quiebra, tu pareja que se cansa), `"consecuencia"` (nace de algo que hiciste o de cómo vives: una marca, tu desempeño, tu salud, un rumor que ya viviste) o `"familia_al_nacer"`. Es **obligatorio** en todo momento que llega solo (sin `semilla`, `viene_de`, `a_pedido`, `actividad` ni `fecha`) y cambia algo grande de la vida: perder la pega (`dejar_trabajo`), empezar o terminar una pareja (`unirse`, `terminar_pareja`, `terminar_union`), un hijo (`tener_hijo`, `adoptar`), un diagnóstico o una licencia (`anotar_ficha`, `dar_licencia*`) o un rival (`conocer('rival')`). La prueba `NaceDeTests` lo revisa; los que ya existían están en `docs/nace-de-pendientes.json`, que solo se achica. Si la respuesta honesta es "un dado igual para todos", no lo escribas: dale una causa (una marca de algo que hizo el jugador, su desempeño, un aviso antes) o conviértelo en un botón (`a_pedido`). Solo documenta: no cambia lo que pasa | — |
| `tono` | Solo en un `dia_clave`. Dice con qué voz se muestra el momento: `"grave"` (un golpe: despido, diagnóstico, desalojo, cobro; la escena ocupa todo lo alto, va la franja roja "Última hora", la ficha con cuándo, dónde y con quién, y el timbre "Registrado" al elegir) o `"buena"` (una buena noticia: titulación, nace un hijo; va la franja verde). Sin `tono` es un momento de rutina, tranquilo. Otro valor, o un `tono` sin `dia_clave`, es un error al cargar | — |
| `hora` | Solo en un `dia_clave`. La hora del día en que pasa, en 24 horas (`"03:00"`, `"17:45"`). Solo se muestra: en un momento grave va grande sobre la escena y en la ficha. Ponla cuando el momento tiene una hora creíble (el terremoto de madrugada, el receptor judicial en la mañana). Sin `hora` se muestra la fecha | — |
| `unico` | Solo una vez en la vida | false |
| `enfriamiento_semanas` | Semanas mínimas antes de que el mismo evento se repita | 0 |
| `veces_maximas` | Cuántas veces como máximo puede pasar en la vida (`unico` es lo mismo que 1). No lo uses en eventos que sacan al jugador de un problema (por ejemplo, salir de DICOM) ni en los buenos momentos de toda la vida: la vejez se queda vacía | sin tope |
| `por_persona` | Con `con`: el tope de `veces_maximas` y las `variantes` se cuentan con cada persona. Con tu pareja de hoy el aniversario empieza desde su primer texto, aunque con la anterior ya hayas vivido todas sus formas; y nunca se lee dos veces igual con la misma persona | false |
| `variantes` | Otras claves de texto para contar la escena cuando vuelve a pasar: la 1.ª vez se usa `texto`, la 2.ª la primera variante, y así; al acabarse vuelven a empezar. Las opciones son las mismas, así que cada variante debe calzar con ellas. Convención: `<id>.2`, `<id>.3`… | — |
| `probabilidad_anual` | Probabilidad real de que ocurra en un año (0 a 1), por ejemplo `0.04` para un robo según ENUSC. El evento no compite por `peso`: cada semana tiene su propia oportunidad. Úsala cuando haya una estadística | — |
| `efectos` | Se aplican apenas ocurre | — |
| `opciones` | Lo que puede elegir el jugador; cada una con `texto`, `condiciones` y `efectos`. Con `"urgente": true` la opción corre contra el tiempo (tratarse, repactar antes del embargo): la pantalla la marca con borde rojo y la palabra "Urgente"; solo cambia cómo se ve. Para la carta del momento al centro (11-12-2026): `"icono"` es el emoji de la opción (su PNG de Twemoji en `Resources/Iconos`); en `lang/`, `<texto>.corta` es su nombre corto en la carta (si falta, va el texto entero) y `<texto>.ojo` una advertencia que se suma a lo que pierdes; `<texto>.bien` (D8-E2d-2) suma lo que ganas cuando no se lee en los efectos (más me gusta, que nadie más la vea). Lo que ganas y pierdes, el precio y la opción que te conviene (por tu energía y la `tendencia`) los saca la carta de los `efectos` La costumbre que vuelve (idea 42 de Vida ágil): `"costumbre_vuelve": { "veces": 4, "semilla": "semilla.costumbre.x" }` planta esa semilla cuando el jugador elige esta opción por esa vez con la misma persona (o sin nadie), las elija él o su costumbre, y solo una vez (`Events.HabitReturnRules`); si el momento pasa con alguien, esa persona queda de testigo. Su momento de vuelta va con `"con": "testigo"` en `packs/base/events/costumbre.json` | — |
| `opciones[].tendencia` | Qué tan atractiva es la opción para quien decide solo (el simulador y, más adelante, los personajes del mundo), como número de 0 en adelante. Ejemplo: `"jugador.amabilidad"` o `"(100 - jugador.responsabilidad) / 3"`. El jugador no la ve. Si falta, vale 50 | 50 |
| `opciones_carreras` | Agrega una opción por cada nivel de carrera, antes de las propias (ver Carrera) | false |
| `con` | Con quién pasa: `conocido` o `cualquiera` (como en las acciones: alguien con quien tienes relación sin ser familia, pareja, amistad, rival ni ex; o cualquier persona viva de tu vida), `alguien_nuevo_de_tu_pareja` (D4d2: igual, pero la persona nueva es alguien de la vida de tu pareja que le podría gustar a ella; con quien te engaña; necesita pareja), `alguien_nuevo` (D4d1: alguien que conoces ahí mismo, en un lugar real de tu horario; al pasar, el juego crea a una persona con nombre que te podría gustar y queda como conocido; sus `condiciones` no pueden usar `persona` y no sirve `a_pedido`, en semillas ni en cumpleaños), `madre`, `padre`, `pareja`, `hijo`, `amigo`, `colega`, `rival`, `ex`, `companero` (alguien de tu curso: se elige más seguido a quien quieres más), `apoderado` (quien va a las reuniones del colegio: tu mamá, o tu papá si no está; en los textos `{persona}` dice "tu mamá" o "tu papá") o `profe` (tu profe jefe; en los textos `{persona}` dice "la profe Carolina" o "el profe Juan", así que no la pongas al empezar una frase), `jefe` (tu jefe o jefa del trabajo; `{persona}` dice "tu jefa Carolina" o "tu jefe Juan"), `equipo` (un colega de tu equipo de hoy: se elige más seguido a quien se quieren más) `companero_casa` (un roomie que vive contigo y comparte el arriendo; con varios, cualquiera que cumpla las condiciones), `respondio_aviso` (D7a-2b: alguien que respondió tu aviso de "busco roomie" y todavía no eliges; también escribe por Mensajito), `vecino` (D7a-5c: uno de tus vecinos con nombre; llegan dos cuando arriendas, gente de tu comuna, y cambian si te cambias de casa) `medico` (D8-1b: el médico de tu hora médica de esta semana; si no tienes hora, los que ya te atendieron, el de más consultas primero), `corredor` (D7b-1b: el corredor que te muestra la casa que estás viendo; si no estás viendo ninguna, los que te mostraron casas antes), `flechazo` (la persona de tu cita de Flechazo de esta semana; si no hay cita, la última que conociste por Flechazo) `socio` (tu socio en el negocio) `match_flechazo` (D15-7: alguien con quien hiciste match en Flechazo y sigues hablando, aunque aún no salgan) o `dato_gano` (D15-7: quien te pasó un dato de adentro de la bolsa con el que ganaste plata, mientras la bolsa lo recuerde), o `fallecido` (N14: alguien de tu vida que murió, el más reciente primero; ver "Duelo"). En un evento de `semilla` también puede ser `testigo` (rediseño R7d): pasa con quien vio lo que hiciste, el testigo vivo más antiguo de la semilla (el amigo al que le prestaste plata, quien te recomendó), y `{persona}` dice su nombre (o "tu mamá", "tu papá"). Si no queda ningún testigo vivo, no pasa. Un evento de semilla respeta, como cualquier otro, su `unico`, sus `veces_maximas` y su `enfriamiento_semanas`. Al ocurrir se elige a una persona de verdad, con nombre (si no hay nadie así, no pasa). En el evento se le habla como `persona` (`persona.carino += 3`, `plantar('semilla.x', persona)`) y en los textos de la escena y de las opciones `{persona}` se cambia por su nombre. En el diario no se usa `{persona}` | — |
| `lugar` | Dónde pasa: clave `lugar.<nombre>` con su texto en `lang/` ("La plaza", "Tu sala"). La pantalla lo muestra junto a la persona | — |
| `probabilidad_por` | Expresión que multiplica `probabilidad_anual` según dónde vive o cómo está el jugador (D7a-5c). Con `"probabilidad_anual": 1` y `"probabilidad_por": "jugador.vecinos * jugador.denuncias_comuna / 100000"`, a cada vecino le roban con la tasa real de denuncias de la comuna. Necesita `probabilidad_anual` y no va con `fecha` ni `actividad` | — |
| `actividad` | El momento nace de tu horario: solo pasa si esa actividad está en tu semana. Pide `probabilidad_anual`, que es la probabilidad en un año haciéndola **una vez por semana** (si la haces tres veces, es más probable) | — |
| `regla` | Grupo para las reglas propias del jugador (`regla.prueba`, con su texto en `lang/`: "Cuando hay prueba o tarea"). Cuando el jugador elige "hacer esto siempre", la regla sirve para todos los eventos del grupo. Sin grupo, sirve solo para este evento. Un `dia_clave` y un evento de `semilla` nunca admiten regla: se viven cada vez | — |
| `sin_regla` | `true` si el momento no ofrece "Responder así las próximas veces" (se vive una vez por algo que hizo el jugador, como bajar la app falsa de Vitrina) | `false` |
| `opciones[].regla` | Qué es la opción para las reglas del grupo (`estudiar`, `copiar`): opciones de eventos distintos con el mismo valor son "lo mismo". Pide `regla` en el evento | su texto |
| `{ramo}`, `{nota}` | En los textos de un evento se cambian por el ramo de la prueba anunciada o devuelta ("Matemática") y su nota ("5,8") | — |
| `{empresa}` | En los textos de la búsqueda de trabajo (entrevista y oferta) se cambia por la empresa que te llamó ("Moda Cordillera"): una de `nombres_empresa` de la carrera u oficio si postulas a un área, o de `economia.busqueda_trabajo.empresas` del país si buscas cualquier trabajo. Si no hay nombres, dice "una empresa". Al aceptar, entras a esa empresa | — |
| `a_pedido` | El momento lo **pide el jugador** con un botón (rediseño R6c): `{ "texto": "accion.pega.pedir_aumento", "icono": "subir", "por_ano": "0.2 + jugador.extraversion / 400" }`. Nunca pasa solo: aparece como botón mientras se cumplan sus `condiciones` (y `enfriamiento_semanas`, y haya alguien para `con`) y, al apretarlo, pasa ahí mismo. `texto` es la clave del botón y empieza con `accion.`; `icono` es su dibujo (obligatorio: el nombre de un `accion.*` de `Icons.cs`, como `subir`, `puerta`, `sol`); `por_ano` dice cuántas veces al año lo pediría alguien con esa personalidad, solo para el simulador de vidas. No lleva `actividad`, `fecha`, `probabilidad_anual` ni `semilla`, y necesita `con` o `lugar`. Los de `lugar.trabajo` salen en la pantalla de tu equipo; los de `lugar.dinero` salen en Tu dinero, en "Lo que decides tú" (revisar la compra, el plan, el transporte, repactar una deuda, irte de la casa: R7b, `LifePresenter.MoneyActions()`); los que tienen un `texto` que empieza con `accion.busqueda.` salen en Trabajo cuando no tienes pega, en "Tu búsqueda" (D15-3g: empezar a buscar, cambiar la forma de buscar; `LifePresenter.JobSearchPage()`); los de `lugar.sala`, `lugar.colegio` y `lugar.sala_u` salen en Estudios, en "Lo que decides tú" (D5a3: copiar en la prueba que viene, hacer la cimarra; `LifePresenter.StudyActions()`), aunque tengan `con`; los demás con `con` salen como botones en la línea de cada persona de "Tu gente" que calce (futuros juntos, R6d): recomendarla en tu pega, proponerle vivir juntos. En el código: `LifeSession.Requestable()`, `LifeSession.Request(id)`, y con una persona `LifeSession.RequestableWith(personId)` y `LifeSession.Request(id, personId)` | — |
| `fecha` | El momento tiene fecha: `"24-12"` (día-mes) pasa la semana de ese día, y `"cumpleanos"` la semana del cumpleaños de la persona de `con`. Pasa como mucho una vez al año. `"hora_medica"` (D8-1b) pasa la semana de la hora médica del jugador, cada vez que pide una (ver "Dónde atenderse"). `"visita_casa"` (D7b-1b) pasa la semana de la visita a una casa en venta que pidió en la app de casas, cada vez que pide una (ver "Comprar casa"). `"preaprobacion_casa"` (D7b-1c) pasa la semana en que un banco le aprueba el crédito de la casa que eligió. `"licencia_rechazada"` (D8-2a) pasa cuando le rechazaron la licencia médica y todavía puede reclamar (ver "Licencias médicas"). `"noche"` (D8-E2a) pasa cuando algo de su última noche afuera lo espera (ver "La noche"). `"entrevista_presencial"` (D15-3f) pasa mientras haya algo de la entrevista en la oficina que mostrar: la semana de la cita (y la siguiente, si no alcanzó), la oferta en persona abierta o la carta oferta que ya llegó por correo (ver "Entrevista en la oficina"). Con `probabilidad_anual`, esa es la probabilidad de que ese año se viva como momento | — |

Un evento sin opciones se resuelve solo. Si lo provocó una semilla, la semilla se cierra al terminar el evento.

**Momentos que se juntan al cierre del período (pedido de Isaias del 10-12-2026).** Al avanzar un mes o un año, los momentos del jugador no detienen el tiempo: se juntan (como mucho 6) y salen seguidos al cerrar el período, los `dia_clave` primero y después por fecha. El paquete no tiene que marcar nada; el núcleo lo deduce de los efectos de las opciones:

- Si alguna opción usa `jugador.preparar_prueba`, `jugador.copiar_en_prueba`, `jugador.hacer_tarea` o `jugador.entregar`, el momento **se decide en su semana por costumbre** (la `tendencia` de cada opción), porque la prueba o la tarea llegan antes del cierre. Avanzando por semana se vive como siempre.
- Si alguna opción necesita que siga igual lo que hizo posible el momento (la pega: `desempeno`, `amonestaciones`, `ascender`...; la pareja: `unirse`, `terminar_pareja`; la entrevista, la llamada, la oferta, la hora médica, las causas; lista completa en `EventDefinition.StateNeedingEffects`) y al cierre sus `condiciones` ya no se cumplen, el momento se cae sin pasar nada.
- El momento con alguien que murió después de que pasó también se cae; el que es por alguien que ya había muerto (el velorio, el duelo) se vive igual.
- Lo demás (las Fiestas Patrias, un cumpleaños en el colegio) se vive al cierre aunque su fecha ya pasó: pasó, y la pantalla dice cuándo.

### Momentos (rediseño R2b)

Regla del rediseño (`docs/archivo/rediseno-vida.md`): **un momento detiene el tiempo solo si tiene persona o lugar con nombre y algo en juego**. Por eso un evento con `actividad` o `fecha` debe tener `con` o `lugar` (la carga lo revisa). Ejemplo, en `packs/base/events/rutina.json`:

```json
{
  "id": "evento.rutina.fuente_quebrada",
  "actividad": "actividad.ayudar_casa",
  "con": "madre",
  "lugar": "lugar.casa",
  "condiciones": "jugador.edad >= 8 && jugador.edad < 15",
  "probabilidad_anual": 0.6,
  "unico": true,
  "opciones": [
    { "texto": "opcion.rutina.fuente_quebrada.contar", "efectos": ["persona.confianza += 4"] },
    { "texto": "opcion.rutina.fuente_quebrada.esconder", "efectos": ["plantar('semilla.fuente_escondida', persona)"] }
  ]
}
```

Cada semana se prueba, en este orden: lo que despierta una semilla, los momentos con fecha de esta semana, los momentos de tu horario, los eventos con `probabilidad_anual` y, al final, uno al azar por `peso`. Los momentos tienen su propio azar, así que agregar uno no cambia qué otros eventos salen. Regla de repeticiones (R7): un evento no se vuelve a leer igual con la misma persona (o sin persona). Usa `con` para que hable de alguien con nombre, `unico` o `veces_maximas` con `variantes` (y `por_persona` si el tope es con cada persona), para que un cumpleaños no se lea igual cada año. El simulador de vidas cuenta lo que se rompe en la sección "Repeticiones sin razón": el mismo texto con la misma persona o sin persona (lo que pide el jugador con un botón no cuenta).

## Capítulos del año (chapters/)

Cada año de la vida se cierra como un **capítulo del diario** con título propio. El título no se inventa: lo da una línea del diario que de verdad se escribió ese año. Cada archivo de `chapters/` es una lista:

```json
[
  { "diario": "diario.muerte_madre", "titulo": "capitulo.muerte_madre", "peso": 10 },
  { "diario": "diario.amigo_se_va", "titulo": "capitulo.amigo_se_va", "peso": 6 }
]
```

| Campo | Qué es |
|---|---|
| `diario` | La clave de la línea del diario (tiene que existir en `lang/`) |
| `titulo` | La clave del título en `lang/` ("El año en que murió mi mamá"). Puede usar `{persona}`: el nombre de la persona ligada a una semilla plantada ese mismo día; si no hay nadie, esa línea no titula el año |
| `peso` | 1 a 10: cuánto marca el año. 10 es lo que cambia la vida (nacer, morir alguien cercano); 1, algo que apenas se nota |

Reglas:

- Gana la línea de más peso del año; si empatan, la más nueva.
- Un mismo título (su texto) sale **una sola vez por vida**: si ya tituló un año anterior, gana la siguiente línea de ese año.
- Si ninguna línea del año da título, el año se llama por la edad ("El año en que cumplí 9"; el primero, "El año en que nací").
- Pon cada título en el paquete donde vive su línea del diario, y escribe los textos en primera persona y sin palabras de un solo país en `base` (las variantes `es-AR` pueden cambiarlos).

## Recuerdos de la infancia (infancia/)

Quien parte desde los 18 ve **"Tus 17 años"**: a lo más seis momentos, de a uno, y su carnet. Los elige el núcleo (`LifePresenter.Childhood`) entre lo que de verdad pasó: el nacimiento, la decisión que más tardó en volver (cuando se tomó y cuando volvió), algo de otro signo que volvió y los años que más pesan según `chapters/`. Cada archivo de `infancia/` solo dice **cómo se cuenta**:

```json
[
  { "de": "diario.familia.separacion_papas", "titulo": "infancia.familia.separacion_papas.titulo", "linea": "infancia.familia.separacion_papas.linea", "con": "padres", "en_casa": true },
  { "de": "semilla.compartio_juguete", "titulo": "...", "linea": "...", "vuelve": "...", "vuelve_linea": "..." }
]
```

| Campo | Qué es |
|---|---|
| `de` | La línea del diario o la semilla |
| `titulo`, `linea` | Un título de pocas palabras y, si hace falta, una frase. En segunda persona ("Prestaste tu autito"). El título puede usar `{persona}` |
| `vuelve`, `vuelve_linea` | Solo en semillas: cómo se cuenta cuando vuelve |
| `con`, `vuelve_con` | De quién es la cara cuando el momento no lo dice: `madre`, `padre`, `padres` o `hermano` (quien nació ese año) |
| `objeto`, `vuelve_objeto` | Opcional. El objeto 3D que sale contigo en la foto cuando el momento no tiene un lugar que mostrar (`escena.casa.juguetes`). Tiene que existir en `Resources/Modelos` y ser algo de ese momento |
| `en_casa` | Si el momento no dice su lugar, la foto es en tu casa. Sin lugar ni `en_casa`, la foto es tu cara a esa edad |

Lo que no tiene texto propio se cuenta como quedó en el diario. Si agregas una semilla que puede volver antes de los 18 o un título de capítulo de la infancia, agrega también su recuerdo.

## Noticias (news/)

El diario de noticias cuenta lo que le pasa al **país** (o a una ciudad): un temblor, un temporal, una crisis, unas elecciones, algo que se vuelve viral. Una noticia **no toca al jugador**: no le baja la salud ni le cobra nada. Solo puede cambiar lo del país (el ciclo económico, la inflación, una ley) y queda en el diario de noticias (en Unity, el diario mural). Lo que le pase al jugador lo decide un **evento** que lee la noticia con `noticia_reciente(...)`, y sus opciones dependen de lo que él eligió antes (si armó la mochila de emergencia, si arrienda, si tiene hijos). Así se cumple la regla de que nada se inventa: el mundo pasa, y lo que te pasa a ti es consecuencia de tus decisiones.

Las noticias de un paquete de país solo salen en ese país; las del paquete base, en cualquiera (deben usar solo leyes y datos que todos los países tengan). Cada semana, cada noticia tiene su propia oportunidad según su `probabilidad_anual`, sin quitarle el lugar a los eventos. El mundo recuerda las noticias de los últimos 12 años (así el guardado sigue liviano): una espera o un `noticia_reciente` más largo que eso no sirve.

```json
[
  { "id": "noticia.chile.sistema_frontal", "tema": "clima", "probabilidad_anual": 0.99, "enfriamiento_semanas": 4,
    "ciudades": ["ciudad.santiago"], "condiciones": "mundo.mes >= 5 && mundo.mes <= 8",
    "variantes": ["noticia.chile.sistema_frontal.2"] },
  { "id": "noticia.argentina.devaluacion", "tema": "economia", "probabilidad_anual": 0.15,
    "condiciones": "mundo.regimen_inflacion == 'economia.inflacion.alta'", "efectos": ["cambiar_inflacion('economia.inflacion.muy_alta')"] }
]
```

| Campo | Qué es | Por defecto |
|---|---|---|
| `id` | Id estable, empieza con `noticia.` | obligatorio |
| `texto` | Clave del titular | el mismo id |
| `variantes` | Otros titulares para cuando vuelve a salir en el mismo país (como en los eventos) | — |
| `tema` | `sismo`, `clima`, `economia`, `politica`, `sociedad`, `viral` o `salud`: la pantalla lo usa para el dibujo | obligatorio |
| `probabilidad_anual` | Probabilidad real de que pase en un año (mayor que 0, máximo 1). Ojo: con una condición de temporada (4 meses), la oportunidad semanal es la misma, así que pasa menos en el año; `1` hace que salga la primera semana en que se cumple la condición | obligatorio |
| `condiciones` | Cuándo puede pasar. **Solo puede leer el mundo** (`mundo.mes`, `mundo.ciclo`, `mundo.inflacion`, `ley(...)`, `noticia_reciente(...)`): usar `jugador` es un error | siempre |
| `enfriamiento_semanas` | Semanas mínimas antes de que vuelva a salir en el mismo país | 0 |
| `ciudades` | Si se pone, solo sale para quien vive en esas ciudades (un temporal en Santiago). Si no, es de todo el país | todo el país |
| `efectos` | Solo `cambiar_ciclo`, `cambiar_inflacion` o `cambiar_ley`. Cambiar al jugador es un error | — |

**Un evento que sigue a la noticia:** `"condiciones": "noticia_reciente('noticia.chile.terremoto', 2) && jugador.edad >= 4"` con `"probabilidad_anual": 1` pasa la primera semana después de la noticia. Para que pase un tiempo después (una semana después del temblor, en la tele recomiendan armar la mochila): `noticia_reciente('noticia.chile.temblor', 6) && !noticia_reciente('noticia.chile.temblor', 1)`. Lo rutinario (un temblor más, otras Fiestas Patrias) puede quedar solo en el diario de noticias: el evento personal lleva `veces_maximas` y la noticia sigue saliendo.

## Objetos de la escena (scene/)

Para que la escena 3D cambie con la vida, un paquete puede traer objetos en `scene/*.json` (una lista). Cada objeto aparece mientras su condición se cumpla para el jugador; no lleva texto para el jugador. La pantalla dibuja los ids que conoce (en Unity, `SceneObjectBuilder`) y salta los demás, así un objeto nuevo en un paquete nunca rompe el juego: solo no se ve hasta que se le da forma.

```json
[
  { "id": "escena.casa.libros", "lugar": "casa", "condiciones": "jugador.estudia != nada" },
  { "id": "escena.casa.cuentas", "lugar": "casa", "condiciones": "jugador.moroso || jugador.meses_en_rojo >= 3" }
]
```

| Campo | Qué es |
|---|---|
| `id` | Id estable: `escena.<lugar>.<nombre>` |
| `lugar` | `casa`, `barrio` o `trabajo` |
| `condiciones` | Cuándo se ve (obligatorio). Las decisiones se pueden conectar con marcas: un efecto `jugador.marcar('tiene_perro')` y un objeto con `jugador.tiene('tiene_perro')` |

Los objetos de la salud (paquete de Chile): `escena.casa.bono_y_receta` (se atendió en las últimas 4 semanas), `escena.casa.carpeta_isapre` (tiene un plan de isapre) y `escena.casa.licencia_reposo` (está con licencia médica: el velador junto a la cama con la licencia timbrada, los remedios, el vaso de agua y la lámpara; la cama queda libre para la persona acostada; D8-2b) y `escena.casa.muletas` (su licencia es por un accidente: dos muletas canadienses apoyadas en el muro, la bota ortopédica en el piso y el sobre de la radiografía en la cama; D8-2c). Las enfermedades comunes (D8-E1b): `escena.casa.resfriado` (resfrío o influenza en las últimas 2 semanas: la caja de pañuelos y los pañuelos usados sobre la cama, y el basurero al lado) y `escena.casa.guatero` (lumbago en las últimas 3 semanas: el guatero con funda tejida sobre la cama y la caja del antiinflamatorio).

Los objetos que vienen de las noticias (paquete de Chile): `escena.casa.mochila_emergencia` (armó la mochila), `escena.casa.grietas` (dejó la casa sin reparar después del terremoto), `escena.casa.velas` (temporal de las últimas 2 semanas) y `escena.barrio.escombros` (terremoto de los últimos 3 meses).

Los objetos de la casa del paquete base: libros, mochila, diploma, notebook, avisos de trabajo, cartas de rechazo (desde 2 entrevistas sin quedar), ropa de entrevista (con una entrevista u oferta pendiente), celular (si tiene) y su aviso encendido (`escena.casa.celular_avisos`, con correos sin leer), la billetera con la tarjeta de débito (`escena.casa.billetera_tarjeta`, desde que abres tu cuenta en el banco), cuentas impagas, remedios, la cajetilla y el cenicero de quien fuma (`escena.casa.cigarros`), flores, desorden, juguetes, foto con la pareja, foto del recuerdo, mecedora y una vela con la foto de quien murió (`escena.casa.vela_recuerdo`, mientras hay duelo). Además, Unity nubla el cielo cuando la felicidad baja.

## Celular y correo (apps/ y mail/)

El celular es un objeto de la vida: alguien se lo da (los papás, con `jugador.dar_celular()`), se compra, se pierde o se lo roban (`jugador.perder_celular()`). Adentro tiene apps; las de un paquete van en `apps/*.json` (una lista) y siempre son parodias, nunca una marca real:

```json
[
  { "id": "app.correo", "de_fabrica": true },
  { "id": "app.instante" }
]
```

| Campo | Qué es |
|---|---|
| `id` | Id estable: `app.<nombre>`. Es también la clave del nombre de la app en lang/ |
| `de_fabrica` | Si viene en todo celular nuevo (las demás se instalan con `jugador.instalar_app('app.x')`) |
| `edad_minima` | Vitrina: la edad que pide para bajarla, como la app real parecida (13 redes y videos, 18 citas e inversiones). 0 si falta |
| `verifica_edad` | Si revisa la edad de verdad (con carnet o cuenta del banco): ahí no se puede mentir. `false` si falta |
| `requisito` | Lo que pide además: `cuenta` (cuenta en el banco) o nada |
| `en_vitrina` | Si aparece en Vitrina (`true` si falta; las de fábrica nunca) |
| `de_tu_gente` | Si es una app que usa tu gente (mensajes, fotos, videos, música): su ficha muestra 2 o 3 caras de tu gente con edad para usarla y "Para ti" te la sugiere al cumplir la edad (`false` si falta) |
| `categoria` | Apps del celular (27-12-2026): la categoría de la app en Vitrina (`tu_gente`, `plata`, `trabajo`, `casa`, `videos`, `musica`, `citas`), para las pastillas de Categorías; su nombre va en la tabla de idioma con la clave `vitrina.categoria.<categoría>` (vacío si falta) |
| `desconecta` | Vitrina parte 3: si borrarla es dejar una red (Instante, MiTubo). Mientras no bajes otra queda la marca `vitrina.desconectado`, que da un tiempo libre más al mes (`tiempo.sin_redes` en el tiempo libre del país, con `cuanto` negativo), y al mes llega `evento.vitrina.un_mes_sin` (`false` si falta) |
| `imita` | Vitrina parte 3b: si es una **app falsa** casi igual a otra (`"app.banco"`). No sale en el catálogo: aparece al lado de la verdadera, con el nombre de esa con una letra cambiada (la última "l" pasa a "i"; si no hay, la última "o" pasa a cero) y el logo casi igual, solo si cumples lo que pide la verdadera (la cuenta), no la tienes y no la has visto antes. Vacío si falta |
| `probabilidad_anual` | Con `imita`: la probabilidad de que la app falsa aparezca cada año (el mismo azar todo el año) |
| `permisos` | Vitrina parte 3b: lo que pide la app al abrirla por primera vez (`"ubicacion"`, `"contactos"`, `"fotos"`). Vacío si no pide nada |
| `diario` | El logo de tu app en Tu vida (idea 14 de los logos): comienzos de las claves del diario que pasan en esta app (`"diario.flechazo."`). Esas líneas llevan su sello en la línea de tu vida y en los capítulos; si varias apps calzan, gana el comienzo más largo. Vacío si falta |

**Vitrina** (`Devices.AppStoreRules`, acordada con Isaias el 12-12-2026, ver `docs/publicacion.md` 7.8): la tienda de apps del celular. Las apps se bajan gratis si cumples lo que piden; `AppStoreRules.Status` dice si se puede, si ya la tienes, si te falta edad (y cuántos años), cuenta o celular. Un menor puede **mentir su edad** en las apps que no la revisan: `jugador.puede_mentir_edad('app.x')` lo pregunta y `jugador.bajar_app_mintiendo('app.x')` la baja y deja las marcas `vitrina.edad_falsa` y `vitrina.edad_falsa.<app>`. `jugador.apps_edad_falsa` dice si todavía tiene alguna app bajada mintiendo sin la edad (lo que te instalaron tus papás no cuenta, y al cumplir la edad deja de contar); `jugador.borrar_apps_edad_falsa()` las borra. Los riesgos son momentos de `packs/base/events/vitrina.json`: una compañera te dice que mientas a los 10-12; meses después tu mamá o tu papá se entera (pedir perdón, decir que todos la tienen = sin celular 3 meses, negarlo = si te pillan, 6 meses), Instante te cierra la cuenta (15 % al año, estimación) y un desconocido adulto te escribe (10 % al año, estimación; seguir hablando deja la marca `victima.acoso_en_linea` para el módulo de Justicia). 

**Vitrina, parte 2 (13-12-2026): las apps ya no aparecen solas.** Vitrina (`app.vitrina`) viene de fábrica. Fuera de las de fábrica, el celular muestra solo lo que bajaste ("la vida te avisa y tú la bajas"): `AppStoreRules.Suggestions` arma "Para ti" con el motivo de cada una (tu banco te pidió su app al abrir la cuenta, estás buscando trabajo, ya tienes edad para buscar casa o invertir, tu gente la usa); las de tu vida cuentan en el globo del ícono de Vitrina. `PurchaseRules.HasApp` y `StockMarketRules.HasApp` piden la app bajada; el simulador baja las de tu vida cada mes (como antes, cuando aparecían solas) y las partidas guardadas reciben las que ya veían (migración 116 → 117). Querer bajar una app sin la edad abre la **carta al centro** `evento.vitrina.mentir_edad` (`LifeSession.AskToLieForApp`): la app pedida queda en la marca `vitrina.pide.<app>` mientras decides; `jugador.pide_app` dice si hay una, `jugador.bajar_app_pedida_mintiendo()` la baja mintiendo y `jugador.dejar_app_pedida()` la olvida. En los textos de ese momento `{app}` dice el nombre de la app y `{edad_app}` la edad que pide; la carta lleva el logo de la app (`MomentCardView.AppId`).

**Vitrina, parte 3 (16-12-2026): borrar, control parental y reseñas.** Ideas 10, 7 y 2 de los bocetos aprobados.
- **Borrar una app** (`LifeSession.UninstallApp`, `AppStoreRules.Uninstall`): todas menos las de fábrica. Queda la marca `vitrina.borrada.<app>` (se va al volver a bajarla; la que borraste sigue en "Para ti" pero ya no cuenta en el globo). Si la app tiene `desconecta`, empieza la desconexión: marcas `vitrina.desconectado` y `vitrina.desconectado.<app>`, un tiempo libre más al mes y, cuatro semanas después, la semilla `semilla.vitrina.un_mes_sin` despierta su momento (seguir así o `jugador.volver_a_bajar_red()`, que la baja de nuevo y termina la desconexión). Borrar Flechazo con pareja puede traer `evento.vitrina.borraste_flechazo`.
- **Control parental** (`AppStoreRules.Supervisor`): antes de la edad de la ley `ley.edad_consentimiento_datos` del país (Chile 14, Argentina 13), si tu mamá (o tu papá, si no está) tiene responsabilidad 60 o más (estimación), cada descarga le pide permiso y no se puede mentir la edad (la cuenta sabe tu edad de verdad). `LifeSession.AskParentForApp` abre la carta `evento.vitrina.pedir_permiso` (`con: apoderado`): la app queda en `vitrina.permiso.pide.<app>`; `jugador.pide_permiso_app` dice si hay una; `jugador.pedir_permiso_app(puntos)` deja que tu mamá decida (dice que sí con 0,3 + amabilidad / 200 + puntos / 100, entre 5 % y 95 %, estimación) y anota `diario.vitrina.permiso_si` o `_no` (con su Mensajito); `jugador.dejar_permiso_pedido()` no la pide. Un no dura hasta tu próximo cumpleaños.
- **Reseñas de tu gente** (`LifePresenter.Vitrina`, `AppStoreRules.ReviewStars`): en la ficha, quien más te quiere y la persona de tu gente que opina más distinto, con sus estrellas según cómo es (sociable y abierto: le gustan las redes; ordenado: las de plata; angustiado: menos las citas y la bolsa; mayores de 35: menos las redes). El texto es `vitrina.resena.<app sin "app.">.alta|media|baja` (4-5, 3 o 1-2 estrellas).
- En los textos de las cartas de Vitrina `{app}` dice la app de la carta (la pedida, la del permiso o la que borraste) y la carta lleva su logo.

**Vitrina, parte 3b (21-12-2026): la app falsa y los permisos.** Ideas 4 y 5 de los bocetos aprobados.
- **La app falsa** (`AppStoreRules.VisibleFake`, apps con `imita`): bajarla no la instala; `LifeSession.DownloadFakeApp` abre al tiro la carta `evento.vitrina.app_falsa` (la app queda en `vitrina.falsa.pide.<app>`; `jugador.pide_app_falsa` dice si hay una; `{app}` dice el nombre casi igual y la carta lleva el logo casi igual: `MomentCardView.AppImitates` y `AppBrand`). `jugador.app_falsa('clave')` saca de tu cuenta lo mismo que el robo de la noche (`FraudRules`, movimiento `movimiento.fraude` con detalle `fraude.app_falsa`), deja la marca `victima.app_falsa`, anota `diario.vitrina.app_falsa_robo` (correo del banco) y planta `semilla.vitrina.app_falsa`, que la semana siguiente trae `evento.vitrina.app_falsa_denuncia` (denunciar deja la marca `denuncia.app_falsa` para el módulo de Justicia); `'revisar'` anota `diario.vitrina.app_falsa_aviso` (correo del banco) y baja la app verdadera; `'borrar'` solo la borra. Con cualquiera queda `vitrina.falsa_vista.<app>` y no vuelve a salir.
- **Los permisos** (apps con `permisos`): la primera vez que abres la app, `LifeSession.AskAppPermissions` abre la carta `evento.vitrina.permisos` (`vitrina.permisos.pide.<app>`; `jugador.pide_permisos_app`). `jugador.permisos_app('todo')` da las marcas `permiso.ubicacion` y `permiso.contactos`; `'fotos'` solo las fotos; `'nada'` deja `permiso.sin_fotos.<app>` (Instante no ofrece fotos para subir). Queda `vitrina.permisos.<app>` y no se vuelve a preguntar, salvo que en la ficha toques "Cambiar permisos" (`AppStoreRules.ResetAppPermissions`). Quien respondió los permisos de Instante sin dar la ubicación tiene menos probabilidad de que le roben con la casa sola después de subir las vacaciones (`evento.nace.casa_sola`, `probabilidad_por` 0,6, estimación).

**El portal de empleo en la web (14-12-2026).** Sin la app del portal, "Tu búsqueda" abre los avisos igual, en el navegador, como una página web sencilla (la vida real: se puede buscar pega en la web). `JobPortalView.Installed` dice si tienes la app, `WebAddress` la dirección (`web.<marca>` en `lang/`: `vacante.cl`, `laburo.com.ar`) y `Where` lo que se muestra ("Vacante" o "vacante.cl"). Es la misma cuenta: lo que postulas en la web sale en la app al bajarla. La web no avisa: sin app no hay ícono ni globo de lo nuevo. La franja "Mejor en la app" sale hasta que la cierras (`LifeSession.CloseJobPortalWebBanner`, marca `portal_web.franja_cerrada`). Sus textos van en `ui.portal_web.*`.

El **correo** es una cuenta, no está en el aparato: si pierde el celular, el correo sigue. Se crea con `jugador.crear_correo()` y desde ese día le llegan los avisos de su vida. Los correos de un paquete van en `mail/*.json` (una lista):

```json
[
  { "id": "correo.busqueda.rechazo", "remitente": "remitente.seleccion", "tema": "trabajo", "al_anotar": ["diario.busqueda.rechazo"] },
  { "id": "correo.estafa.banco", "remitente": "remitente.banco_falso", "tema": "estafa" }
]
```

| Campo | Qué es |
|---|---|
| `id` | Id estable: `correo.<tema>.<nombre>`. Es la clave del cuerpo del correo; el asunto es `id + ".asunto"` |
| `remitente` | Clave de texto de quien lo manda: `remitente.<nombre>` |
| `tema` | `trabajo`, `estudio`, `banco`, `estado`, `juzgado`, `salud`, `personal`, `publicidad` o `estafa` (la pantalla le pone su ícono) |
| `al_anotar` | Líneas del diario que lo hacen llegar. Así ningún sistema ni evento necesita saber del correo: cuando algo anota `diario.busqueda.rechazo`, al final de esa semana llega el correo de rechazo a quien tiene cuenta. Si falta, solo llega con `jugador.recibir_correo('id')` |
| `condiciones` | Opcional. Condición sobre quien lo recibe, revisada en el momento en que llegaría (por ejemplo `jugador.tiene_app('app.instante')` para el saludo de cumpleaños de Instante). Si no la cumple, ese correo no llega |
| `cada` | Opcional, en vez de `al_anotar`: `"mes"` (primera semana de cada mes), `"cuatrimestre"` (enero, mayo y septiembre) o `"anio"`. Obliga a poner `condiciones`, porque un correo periódico siempre viene de algo que el personaje tiene (regla "nada se inventa"): la liquidación con `jugador.trabaja && jugador.tipo_trabajo == 'dependiente'`, el estado de cuenta con `jugador.tiene('tarjeta_credito')`, la cartola de la AFP con `jugador.meses_cotizados > 0` |
| `en_mes` | Con `"cada": "anio"`, el mes (1 a 12) en que llega, en su primera semana. Ejemplo: la inscripción de asignaturas en marzo (3) y agosto (8) para quien estudia |
| `adjunto` | Opcional. Un documento que viene con el correo y se abre al tocarlo: `documento.ficha_medica` (la ficha médica como estaba el día que llegó el correo, D8-1). Unity la pide con `LifePresenter.MailRecord(posición)`; `documento.liquidacion` (D15-3h: tu liquidación de sueldo con el bruto, cada descuento de ley y el líquido; solo la del último mes, que es la que el juego guarda: `LifePresenter.MailPayslip(posición)`); `documento.resolucion_ayuda` (D8-3b: la respuesta de Senadis a la ayuda técnica que postulaste; `LifePresenter.MailStateAid(posición)` dice qué ayuda, y abre su hoja); `documento.citacion` (D8-E2c-2: la citación del juzgado a la audiencia del juicio con el banco, con el tribunal, el rol, las partes, el mes y la materia; `LifePresenter.MailCourtSummons(posición)`) |

Lo que pasó antes de tener correo nunca llega. Sin cuenta, los correos no llegan (pero el diario sí se escribe). La bandeja guarda los últimos 300 correos. Unity marca un correo como leído con `LifeSession.ReadMail(posición)`.

## Salud: ficha médica (salud/)

La ficha médica (D8-1) es el papel donde queda lo que los médicos le dijeron al jugador. Los diagnósticos y los riesgos por hábitos de un paquete van en `salud/*.json` (un objeto):

```json
{
  "diagnosticos": [
    { "id": "diagnostico.hipertension", "marca": "hipertension", "remedio": "remedio.losartan" }
  ],
  "riesgos": [
    { "id": "riesgo.alimentacion", "edad_minima": 18, "alto": "jugador.compra != nada && jugador.compra != 'compra.basica'" }
  ]
}
```

| Campo | Qué es |
|---|---|
| `diagnosticos[].id` | Id estable: `diagnostico.<nombre>`. Es la clave de su nombre en lang/ |
| `diagnosticos[].marca` | La marca que los eventos ya ponen con ese diagnóstico. Una vida que la tenía antes de existir la ficha lo muestra igual, sin fecha |
| `diagnosticos[].remedio` | Opcional. El remedio diario del tratamiento (`remedio.<nombre>`, con su nombre en lang/ y `id.dosis`). Sale en la ficha mientras se trata |
| `diagnosticos[].agudo` | Opcional (enfermedades comunes, parte 1). `true` en lo que va y viene (un resfrío, un lumbago): cada vez que un médico lo dice queda una línea nueva, y la ficha muestra cuántas veces y la última, sin remedio diario |
| `diagnosticos[].causas` | Opcional. Lo de la vida del jugador que sube el riesgo: `{ "id": "causa.pega_de_carga", "si": "jugador.oficio == 'oficio.maestro'", "por": 2.5 }`. `si` es una condición sobre `jugador` y `mundo`; `por` multiplica el riesgo (de un estudio, o marcado como estimación en SOURCES.md). Lo que dice el médico cuando la ve es la clave `causa.x` en lang/, y `causa.x.bien` cuando está bien. El momento de la enfermedad usa `"probabilidad_por": "jugador.riesgo_enfermedad('diagnostico.x')"`, y `anotar_ficha` guarda las causas que tenía ese día: la consulta (`LifePresenter.LastConsult()`) las dice |
| `diagnosticos[].sin_tratar` | Opcional (B3). Qué pasa si se deja pasar: `{ "se_pasa": 0.9, "salud_mes": 4, "se_complica": [ { "desde": 65, "prob": 0.09 } ] }`. Cada mes puede complicarse (vale la última edad cumplida), pasarse sola o seguir y quitar `salud_mes`. Lo empieza `jugador.dejar_pasar('diagnostico.x')` y lo termina `jugador.tratar_pendiente()` (un médico le pone nombre) o una hora médica de Salud. Se pregunta con `jugador.meses_sin_tratar` y `jugador.sin_tratar_grave` (empeoró, o la salud llegó a 15) |
| `diagnosticos[].riesgo_edad` | Opcional (B3). El riesgo que crece con la edad, escrito con el dato oficial de cada país: `{ "desde": 30, "hasta": 75, "por_pais": { "pais.chile": 0.155 }, "promedio_causas": 1.12 }` es "el 15,5 % la tiene antes de los 75". El riesgo de cada año crece con la cuarta potencia de la edad y suma ese dato. `promedio_causas` descuenta lo que ya aportan las causas. Un evento lo usa con `"probabilidad_anual": 1` y `"probabilidad_por": "jugador.riesgo_edad('diagnostico.x') * jugador.riesgo_enfermedad('diagnostico.x')"`; con `'madre'` o `'padre'` de segundo valor da el de esa persona. **Un país nuevo agrega su dato aquí** |
| `riesgos[].id` | Id estable: `riesgo.<nombre>`. Sus líneas son `id.alto` e `id.bajo` |
| `riesgos[].edad_minima` | Desde qué edad se mira |
| `riesgos[].alto` | Cuándo el riesgo es alto, con lo que el jugador ya decidió (qué compra, cómo se mueve). Nunca se inventa un hábito |

Un evento anota un diagnóstico con `jugador.anotar_ficha('diagnostico.x')` (o con `'sin_tratamiento'` como segundo valor) siempre después de que un médico lo dice: si el evento es con alguien (`con`), esa persona queda como quien lo dijo. La ficha solo crece y no repite una línea igual a la anterior.

**Remedios con precio** (D8-E1c, idea 29). El archivo `salud/remedios.json` del paquete de un país lista lo que cuesta cada remedio en sus farmacias, y la consulta ofrece dónde sacarlo:

| Campo | Qué es |
|---|---|
| `remedios[].id` | El `remedio.x` de un diagnóstico (tiene que recetarlo alguno). Su caja es la clave `remedio.x.caja` en lang/ del país |
| `remedios[].en_cesfam` | `true` si la farmacia del consultorio lo entrega gratis: la opción del Cesfam del momento lleva `jugador.retirar_remedio('diagnostico.x')` |
| `remedios[].formas` | Lista de `{ "id": "forma.bioequivalente", "precio": 1399 }` (precio de la caja en pesos del paquete, que se llevan a hoy con el índice de precios). `forma.popular` solo sale si la comuna donde vive tiene `"farmacia_popular": true` en `comunas` de `salud/`. Cada forma tiene su nombre `forma.x` y su explicación `forma.x.detalle` en lang/ del país |

Comprar (`LifePresenter.BuyMedicine(forma)`) paga la caja hoy (movimiento `movimiento.farmacia` en Tu dinero) y devuelve 3 de salud; sacarlo gratis en el consultorio también. La ficha guarda dónde lo sacó y cuánto pagó.

### Dónde atenderse y la salud de la comuna (D8-1b)

El paquete de un país dice en su `salud/*.json` dónde se atiende la gente y qué se sabe de la salud de cada comuna:

```json
{
  "lugares": [
    { "id": "lugar.salud.chile.consulta", "atencion": "atencion.chile.consulta_particular", "forma": "consulta", "espera_semanas": 0,
      "medicos": [ { "precio": 25000, "bono": 4560 }, { "precio": 40000, "bono": 7440 } ] }
  ],
  "comunas": [
    { "comuna": "comuna.las_condes", "esperanza_vida_mujeres": 85.03, "esperanza_vida_hombres": 79.54, "anio": 2015, "fuente": "fuente.salud.comision_pensiones" }
  ]
}
```

| Campo | Qué es |
|---|---|
| `lugares[].id` | Id estable: `lugar.salud.<país>.<nombre>`. Es también el `lugar` de sus momentos (la escena muestra ese lugar) y la clave de su nombre en lang/ (con `id.descripcion`) |
| `lugares[].atencion` | La atención de `economia.salud.atenciones` del país que se cobra ahí. Si es `solo_publico`, solo entra quien está en la pública |
| `lugares[].forma` | Qué modelo 3D dibuja Unity (`cesfam`, `consulta`) |
| `lugares[].espera_semanas` | En cuántas semanas te dan la hora (0 = esta misma semana) |
| `lugares[].medicos` | Un puesto por médico. La primera vez que entras nace una persona con nombre para cada puesto, de tu ciudad, y es siempre la misma después. `precio` y `bono` (opcionales) reemplazan los de la atención: así hay médicos más baratos y más caros |
| `comunas[].comuna` | Una comuna del país del paquete |
| `comunas[].esperanza_vida_mujeres`, `comunas[].esperanza_vida_hombres` | Años de vida al nacer. Si no hay un dato público, se deja fuera y la pantalla dice "Sin dato público" (nunca se inventa) |
| `comunas[].anio`, `comunas[].fuente` | El año del dato y la clave en lang/ de quién lo midió |

Pedir hora gasta una tarde libre del mes y deja la hora para dentro de `espera_semanas`. El día de la hora pasa el momento de la consulta: un evento con `"fecha": "hora_medica"`, `"con": "medico"` (el médico de tu hora) y el `lugar` del centro, que en sus efectos llama a `jugador.atender_hora()`: se paga lo que cobra ese médico con tu previsión (queda en la cartola del mes) y la consulta se anota. Si esa semana pasa otro momento, la consulta llega la siguiente; si pasan tres semanas sin llegar, la hora se pierde sin pagar. Con tres consultas con la misma persona, es tu médico de cabecera (`persona.consultas_contigo >= 3`): sus momentos le dan al jugador su conclusión, que llega por correo con la ficha adjunta.

### Terapia con psicóloga (D8-4a)

El objeto `"terapia"` de un archivo `salud/` del paquete de un país (Chile: `salud/terapia.json`) dice cómo se va a la psicóloga (`Health.TherapyRules`). Nada empieza solo: tu médica te deriva poniendo la marca `terapia.derivado` en la opción de la consulta (hoy, la depresión), y el momento `evento.chile.terapia.elegir` te deja elegir la forma con `jugador.empezar_terapia('terapia.ges')` o decir que no.

| Campo | Qué es |
|---|---|
| `diagnosticos` | Los diagnósticos con que tu médica deriva (la terapia queda con el más reciente) |
| `formas[].id` | `terapia.<algo>`; su nombre en lang y su explicación en `<id>.detalle` |
| `formas[].pide` | Condición para poder usarla (por ejemplo, Fonasa sin tramo A para el bono). Vacía: todos |
| `formas[].precio_mes`, `formas[].precio_sesion`, `formas[].sesiones_mes` | El mes cuesta `precio_mes + precio_sesion × sesiones_mes`, a precios de hoy |
| `formas[].lugar` | Dónde son las sesiones |
| `avance_por_sesion`, `freno_por_causa`, `apoyo` | Cada sesión avanza `avance_por_sesion`, menos `freno_por_causa` por cada causa del diagnóstico que sigue en tu vida, más `apoyo` si le contaste a alguien (marca `terapia.conto`); al menos 1. Con 100 es el alta |
| `edad_psicologa` | [desde, hasta]: tu psicóloga es una persona con nombre, la misma siempre para esa forma |

Al empezar cada mes se pagan las sesiones (`movimiento.terapia`); sin plata ese mes no vas (`diario.terapia.sin_plata`). Diario: `diario.terapia.empieza`, `diario.terapia.alta` (marca `terapia.alta`, +10 felicidad) y `diario.terapia.dejo` (marca `terapia.dejo`, que es la causa `causa.dejo_terapia` de la depresión: puede volver). En los momentos: `jugador.en_terapia`, `jugador.derivado_psicologa`, `jugador.terapia_forma`, `jugador.terapia_sesiones`, `jugador.terapia_avance`, y los efectos `jugador.avanzar_terapia(n)` (lo que respondes en una sesión) y `jugador.dejar_terapia()`. Las sesiones que detienen el tiempo van con `"con": "psicologa"` (también remitente de Mensajito).

D8-4b: cada forma necesita además `<id>.etiqueta` (dónde atiende: "Cesfam · GES") y `<id>.estilo` (cómo trabaja esa psicóloga), y si tiene `pide`, `<id>.pide` (por qué no la puedes usar). Las sesiones con pregunta pasan en `lugar.salud.psicologa`, que tiene su escena propia (el modelo de Blender `salida.psicologa`). Lo que aprendiste se marca con `jugador.marcar('terapia.aprendio.<algo>')`: su texto es la misma clave y queda en "Tu terapia" para siempre. Desde Salud también se elige psicóloga, se cambia a otra (lo avanzado sigue) o se deja la terapia. Cada mes queda en la tira del ánimo (sesiones y felicidad al cerrar el mes).

**Causas que protegen.** Una causa de un diagnóstico con `por` menor que 1 protege en vez de pesar (por ejemplo `causa.aprendio_terapia`, por 0,64): no lleva texto `.bien`, la médica la nombra con ✓ solo cuando la tienes y no frena las sesiones de terapia.

### Embarazo y fertilidad (D8-5a)

Un hijo nunca aparece de la nada (regla de Isaias del 21-12-2026). Las reglas van en `"fertilidad"` de un archivo `salud/` del paquete base (`Content.FertilityDefinition`, `Health.FertilityRules`, `Health.FertilitySystem`): `por_mes` y `perdida` son tablas por edad de quien se embaraza (`{ "hasta": 34, "valor": 0.22 }`, de menor a mayor; pasada la última edad vale 0), `infertil` (parte de las parejas con dificultad, se decide al empezar a buscar: marca `fertilidad.dificil`), `factor_infertil`, `falla_metodo_anual`, `una_noche`, `edad_minima`, `semanas_noticia`, `semanas_perdida`, `semanas_parto` y `meses_aviso`.

- Al empezar cada mes, si la pareja es de un hombre y una mujer (mismo sexo: donante e in vitro en D8-5b) y no hay embarazo: con `buscando_hijo` (o `no_se_cuidan` en pareja estable) la probabilidad es la de `por_mes` para la edad de ella; si son pareja estable (viven juntos, o pololean hace un año o más) y se cuidan, la de que falle el método. Si queda embarazada, el embarazo (`Character.Pregnancy`, guardado en el jugador aunque se embarace su pareja) decide al empezar si se perderá, según `perdida`.
- `jugador.buscar_hijo()` empieza a buscar (y anota desde cuándo), `jugador.dejar_de_buscar_hijo()` deja de buscar. `jugador.hablar_hijos('ahora' | 'despues' | 'nunca')` (idea J, el momento `a_pedido` `evento.hablar_hijos` en la línea de tu pareja): tu pareja contesta según quién es (`diario.hijos.pareja.<ahora|despues|nunca>`); si los dos quieren ahora, empiezan a buscar; si tú no quieres, queda `no_quiere_hijos`.
- Los pasos son momentos con `"fecha": "embarazo"` y `jugador.embarazo_paso`: `'noticia'` (llama a `jugador.noticia_embarazo()`; si no lo buscaban, `jugador.decidir_embarazo('tener' | 'adopcion' | 'interrumpir' | 'ella')`, donde `interrumpir` solo vale si `ley('ley.aborto') == 'a_peticion'` y `ella` deja decidir a quien está embarazada), `'perdida'` (`jugador.perder_embarazo()`, idea 87; si lo buscaban, siguen buscando) y `'parto'` (`jugador.dar_a_luz()`: nace con sus dos papás aunque se hayan separado; si lo dieron en adopción, otra familia lo cría).
- Condiciones: `jugador.embarazo`, `jugador.embarazo_buscado`, `jugador.lleva_embarazo` (si se embarazó el jugador y no su pareja), `jugador.embarazo_decidido`, `jugador.meses_buscando`, `jugador.mes_embarazo` (de 1 a 9; 0 si no hay embarazo o todavía no lo saben) y `jugador.semanas_desde_perdida` (o `nada`). Con 12 meses buscando sale `evento.embarazo.un_ano_buscando` (seguir, ir a la médica: marca `fertilidad.consultar` para los caminos de D8-5b, o una pausa).
- "¿Te cuidas?" (idea H): el momento `evento.pareja.te_cuidas` sale una vez por pareja, a las dos semanas de salir o pololear, con `jugador.cuidarse('condon' | 'almacen' | 'natural')`. Con `natural` se anota la fecha (es una sola noche: después la pareja se cuida como la mayoría, con `falla_metodo_anual`) (`jugador.semanas_sin_condon`, o `nada`) y, si son hombre y mujer, esa noche puede haber embarazo (`una_noche` × `por_mes`). `jugador.pregunto_cuidarse` dice si con su pareja de hoy ya respondieron. Los contagios (clamidia, gonorrea, sífilis) son diagnósticos con la causa `causa.sin_condon`; sus momentos de síntomas van en el paquete del país.
- Nombre y apellido (idea K): `jugador.dar_a_luz('mama' | 'papa')` elige qué apellido va primero la primera vez con ese papá o mamá; después queda ese orden para todos sus hijos (`jugador.apellido_elegido`). El momento `evento.nace_hijo.apellido` pregunta; `evento.nace_hijo` sale cuando ya está elegido. El nombre se cambia con `LifeSession.NameChild(hijo, nombre)` en sus primeras 4 semanas (pantalla en D8-5c).
- Tratamientos (D8-5b): un país trae `"tratamiento_fertilidad"` en un archivo `salud/` con `caminos` (`id` con `tratamiento.`, `pide`, `precio` por intento, `espera_meses`, `tecnica` `inseminacion` o `in_vitro`, `lugar`) y las tablas por edad `exito_inseminacion` y `exito_in_vitro`. `jugador.examenes_fertilidad()` hace los exámenes (`jugador.fertilidad_examinada`, `jugador.hallazgo_fertilidad`: `normal`, `ovulos`, `semen`, `los_dos` o `sin_causa`, según la marca `fertilidad.dificil`); `jugador.empezar_tratamiento(camino)` paga el primer intento y lo agenda tras la espera (`jugador.puede_tratamiento(camino)`, `jugador.tratamiento`, `jugador.intentos_tratamiento`). Cada mes, si llegó la fecha, el intento resulta (empieza el embarazo buscado) o no: entonces el paso `jugador.tratamiento_paso == 'negativo'` es un momento con `"fecha": "tratamiento"` donde se elige `jugador.reintentar_tratamiento()` (paga otro) o `jugador.dejar_tratamiento()`. Dejar de buscar también termina el tratamiento. Diario: `diario.fertilidad.hallazgo.<hallazgo>`, `.tratamiento`, `.intento_negativo`, `.dejar_tratamiento`. Parejas del mismo sexo (D8-5b-2): `jugador.dos_mamas` y `jugador.dos_papas`; con dos mamás, `jugador.elegir_gestante('yo' | 'pareja')` elige quién lleva el embarazo (`jugador.gestante_elegida`) y desde ahí el tratamiento embaraza a esa persona con donante (los caminos se filtran con `pide`); al nacer, quien la tuvo es la mamá y la otra su segunda mamá, y `jugador.embarazo_dos_mamas` dice si el embarazo es de dos mamás (en `dar_a_luz`, `'mama'` = primero el apellido de quien la tuvo, `'papa'` = el de la otra mamá). Congelar óvulos (D8-5b-3): el país trae `precio_congelar_ovulos` y `mantencion_congelados` (una opción de servicio, la cuota mensual) en `"tratamiento_fertilidad"`; `jugador.congelar_ovulos()` paga, contrata la cuota, deja la marca `fertilidad.ovulos_congelados.<edad>` y anota `diario.fertilidad.ovulos_congelados`; `jugador.ovulos_congelados` es verdad mientras pague la cuota. Un in vitro de quien los congeló resulta según la edad a la que los congeló. En Salud (D8-5c): cada camino lleva `"donante": true` si es para dos mamás, y si tiene `pide` necesita además el texto `<id>.pide` (por qué no lo puedes usar), porque la página "Buscar un hijo" muestra todos los de esa pareja y dice por qué no en los que no puede; desde ahí se piden los exámenes (`LifeSession.AskFertilityExams`, un tiempo libre), se empieza un camino y se deja. "Tu embarazo" muestra la ecografía del mes (`Resources/Ecografias/mes_2` a `mes_9`, de `tools/blender/ecografias.py`) y la pieza (`salida.pieza_bebe_1`, `_2` y `_3`), y en la casa salen `escena.casa.ecografia` desde el tercer mes y `escena.casa.cosas_bebe` desde el quinto.
- Diario: `diario.embarazo.positivo`, `.no_buscado`, `.tener`, `.adopcion`, `.interrumpido`, `.perdida`, `.dio_en_adopcion`, `diario.fertilidad.consultar`, y al nacer `diario.nace_hijo` / `diario.nace_hija`.
- El nombre (D8-5c-2, `ChildNameRules`): la guagua nace con un nombre del país (`nombres` en `country.json`) y en su primer mes se inscribe con el que elijan. Diario: `diario.nombre_hijo.acuerdo` (les gustó a los dos), `.cediste` (el que quería su pareja), `.insististe` (el suyo, aunque a su pareja no le gustó) y `.a_solas` (sin pareja). La marca `nombre.inscrito` queda en la guagua. Cuánto cambian el cariño y el rencor, y cuántos nombres le gustan a su pareja (de 4 a 7 de cada 10), son estimaciones de equilibrio.

### Licencias médicas (D8-2a)

Un archivo `salud/` del paquete de un país puede traer `"licencias"`: cómo funcionan las licencias médicas ahí, con la ley y las cifras reales. Un país sin ese objeto todavía no da licencias (el efecto `dar_licencia` no hace nada).

```json
{
  "licencias": {
    "dias_sin_pago": 3, "hasta_dias_sin_pago": 10, "meses_cotizados": 3,
    "rechazo_publica": 0.065, "rechazo_privada": 0.23, "respuesta_semanas": 1,
    "reclamo_plazo_semanas": 3, "reclamo_respuesta_semanas": 4, "reclamo_gana": 0.658, "reclamo_gana_con_informe": 0.8
  }
}
```

| Campo | Qué es |
|---|---|
| `dias_sin_pago`, `hasta_dias_sin_pago` | Una licencia de `hasta_dias_sin_pago` días o menos no paga sus primeros `dias_sin_pago` días (en Chile, 3 de una licencia de 10 o menos) |
| `meses_cotizados` | Meses en su trabajo que necesita para tener subsidio. Con trabajo informal nunca hay subsidio; a honorarios sí |
| `rechazo_publica`, `rechazo_privada` | Probabilidad de que la rechacen con la previsión pública (Fonasa, la COMPIN) o con un plan privado (la isapre) |
| `respuesta_semanas` | Semanas desde que empieza hasta que la autorizan o la rechazan |
| `reclamo_plazo_semanas`, `reclamo_respuesta_semanas` | Semanas que tiene para reclamar un rechazo, y semanas hasta la respuesta del reclamo |
| `reclamo_gana`, `reclamo_gana_con_informe` | Probabilidad de ganar el reclamo, sin y con un informe de su médico |
| `paga_empleador` | `true` si la licencia la paga el empleador como el sueldo de siempre (Argentina, D8-2d): queda aceptada al tiro con el certificado, no hay subsidio aparte, revisión ni reclamo, y los campos de arriba no hacen falta. Escribe `diario.licencia.empleador` (o `diario.licencia.art` si fue con `dar_licencia_mutual`: un accidente del trabajo, que cubre la ART) |
| `meses_pagados`, `meses_pagados_antiguedad`, `anios_antiguedad`, `por_cargas_de_familia` | Con `paga_empleador`: meses que sigue pagando el sueldo (Argentina: 3), los que paga desde `anios_antiguedad` años en la pega (6 desde los 5), y por cuánto se multiplican con pareja o hijos menores (2). Pasados esos meses, la liquidación deja de pagar los días con licencia |
| `cubre_honorarios` | Si a honorarios también se paga la licencia (por defecto sí, como en Chile; en Argentina `false`: el monotributo no tiene licencia paga) |

La licencia la da un momento con `jugador.dar_licencia('diagnostico.x', días)` (por ejemplo, el cáncer con tratamiento da 90 días). Sin trabajo no hay licencia. Mientras dura:

- no pasan los momentos con `"lugar": "lugar.trabajo"` ni los que tienen `jugador.dejar_trabajo()` en sus efectos (no vas a la pega y no te pueden despedir por necesidades de la empresa; la quiebra sí pasa);
- el empleador paga solo los días trabajados del mes, y el mes no cuenta para la meta de un oficio;
- el subsidio (lo imponible de su sueldo dividido en 30, por día) se paga al autorizarla y cada comienzo de mes, como movimiento `movimiento.subsidio_licencia`.

Cada paso deja una línea en el diario (`diario.licencia.inicio`, `.sin_subsidio`, `.autorizada.compin`, `.autorizada.isapre`, `.rechazada.compin`, `.rechazada.isapre`, `.reclamo`, `.reclamo_ganado`, `.reclamo_perdido`, `.vuelta`); los correos (`mail/`, con el adjunto `documento.licencia`) y los mensajes de tu gente (`chats/`) escuchan esas líneas con `al_anotar`. El rechazo es un momento con `"fecha": "licencia_rechazada"`: pasa mientras se puede reclamar, y sus opciones llaman a `jugador.reclamar_licencia(0)` (sin informe, 1 tarde), `jugador.reclamar_licencia(1)` (con informe, 2 tardes) o `jugador.no_reclamar_licencia()`.

Los accidentes del trabajo y de trayecto (D8-2c, `events/salud_accidentes.json` de Chile) dan la licencia con `jugador.dar_licencia_mutual(...)`: la mutual la autoriza al tiro, la paga sin los días sin pago (`pagador.mutual`) y escribe `diario.licencia.mutual`, que trae su correo y los mensajes de tu gente. El choque de tránsito y la apendicitis (`events/salud_operaciones.json` de base) son licencias comunes. Sus causas son diagnósticos de `salud/ficha.json` (`diagnostico.accidente_trabajo`, `.accidente_trayecto`, `.accidente_transito`, `.apendicitis`).

### Invalidez (D8-3a)

El paquete de un país dice cómo funciona su pensión de invalidez en un archivo `salud/` con el objeto `invalidez` (en Chile, `packs/countries/chile/salud/invalidez.json`). Un país sin ese objeto no tiene invalidez; un país con invalidez necesita `licencias`, porque la invalidez nace de una licencia.

| Campo | Qué dice |
|---|---|
| `edad_maxima` | Desde esa edad ya no se pide: corresponde la pensión de vejez (Chile: 65) |
| `parcial_desde`, `total_desde` | Pérdida de capacidad de trabajo desde la que hay invalidez parcial (0,5) y total (dos tercios) |
| `pension_total`, `pension_parcial` | Parte del ingreso base que paga la pensión si estabas cubierto por el seguro (0,7 y 0,5) |
| `anios_ingreso_base` | Años de sueldos imponibles que promedia el ingreso base (10). Se va promediando cada mes con contrato |
| `sin_seguro_parcial` | Sin seguro, la parte de la pensión de tu propio ahorro que recibes con invalidez parcial (0,7; con total, toda) |
| `pension_solidaria` | La pensión solidaria de invalidez del Estado, al mes: si lo anterior da menos, se recibe este monto |
| `cita_semanas`, `dictamen_semanas` | Semanas desde que la pides hasta la comisión médica, y desde la comisión hasta el dictamen |
| `reclamo_plazo_semanas`, `reclamo_respuesta_semanas` | Semanas para reclamar un rechazo y semanas que tarda la respuesta |
| `aprobacion`, `aprobacion_fuerte`, `aprobacion_exagera` | Probabilidad de que la aprueben si cuentas la verdad, si te haces el fuerte o si exageras |
| `parte_total` | De las aprobadas, la parte que es invalidez total (el resto es parcial) |
| `reclamo_gana`, `reclamo_gana_con_examen`, `precio_examen` | Probabilidad de ganar el reclamo, con un examen nuevo, y lo que cuesta ese examen |
| `licencia_dias` | Días de cada licencia que tu médico te renueva mientras dura el trámite |
| `causas` | Lista de `{ "diagnostico", "secuela", "probabilidad" }`: al terminar una licencia por ese diagnóstico, con esa probabilidad queda la secuela (`secuela.x`, que es también la clave de su texto) y tu médico te propone pedir la pensión |
| `secuelas` | Lista de `{ "id", "puedes", "no_puedes", "caidas_al_ano" }` (D8-3b parte 3): las fichas de lo que deja hacer cada secuela (claves `ficha.x`) y su riesgo al año de caerse en la casa |
| `ayudas` | Lista de ayudas técnicas `{ "id", "secuelas", "grado", "precio", "precio_usada", "ayuda_estado", "devuelve", "sin_ella_no_pasan", "sin_ella_rindes_menos", "baja_caidas" }`: para qué secuelas y grado (`'total'`, `'parcial'` o vacío) sirve, precio nueva y usada (0 si no se vende usada), si la financia el Estado, la ficha de `no_puedes` que devuelve, los lugares de momentos que no pasan sin ella, cuánto baja el desempeño cada mes sin ella y cuánto baja las caídas con ella. Texto en `ayuda.x` y `ayuda.x.detalle` |
| `ayuda_estado` | `{ "id", "meses_postulacion", "mes_respuesta", "tramo_ingresos", "aprobacion" }`: la ayuda del Estado para comprarlas (Chile: Senadis). Se postula solo en esos meses; la respuesta llega en `mes_respuesta` del mismo año; piden invalidez aprobada y estar bajo el tramo de ingresos (estimado con lo que ganas frente a `ingresos_del_pais`); con eso, aprueban con `aprobacion` |

Los pasos que detienen el tiempo son momentos con `"fecha": "invalidez"`; sus condiciones dicen cuál con `jugador.invalidez_paso`: `'propuesta'` (tu médico te lo dice), `'comision'` (te cita la comisión médica), `'rechazo'` (llegó el dictamen rechazado y puedes reclamar) y `'pega'` (aprobada: qué haces con tu trabajo). Cada efecto vale solo en su paso. Cada paso deja una línea en el diario (`diario.invalidez.pedida`, `.comision`, `.aprobada.total`, `.aprobada.parcial`, `.rechazada`, `.reclamo`, `.reclamo_perdido`, `.media_jornada`, `.dejo_pega`), que escuchan los correos y los mensajes de tu gente con `al_anotar`. La pensión llega al empezar cada mes como `movimiento.pension_invalidez`. Las ayudas técnicas anotan `diario.invalidez.ayuda.compro`, `.postulo`, `.aprobada` y `.rechazada`; al comprar sale `movimiento.ayuda_tecnica`. Mientras dura el trámite no se anota la vuelta a la pega: el médico renueva la licencia.

### La noche (D8-E2a)

Salir de noche y volver a la casa (enfermedades conectadas, parte 2, bocetos aprobados por Isaias el 06-12-2026). Va en el campo `noche` de country.json:

```json
"noche": {
  "actividad": "actividad.carrete",
  "costumbre": "vuelta.micro_nocturna",
  "hasta_tarde": 1.5,
  "vueltas": [
    { "id": "vuelta.cabify", "precio": 3700, "riesgos": { "hurto": 0.001, "asalto": 0.0005 } },
    { "id": "vuelta.auto", "precio": 0, "marca": "tiene_auto", "riesgos": { "choque": 0.004 } }
  ]
}
```

| Campo | Qué es |
|---|---|
| `actividad` | La actividad del horario que es salir de noche. Cada bloque en el horario es una noche afuera: se suma a "Tus noches" y se vuelve con la costumbre del jugador, con su riesgo (`NightSystem`) |
| `costumbre` | Cómo vuelve quien todavía no eligió. La costumbre cambia cada vez que elige una vuelta en el momento "¿Cómo vuelves?" |
| `foto` | Opcional (D8-E2d-2): la foto de Instante (`foto.x`, en `instante/`) que queda por decidir al llegar bien a la casa, si el jugador tiene Instante y edad para la cuenta. Entonces `jugador.noche_paso` queda en `'foto'` |
| `hasta_tarde` | Por cuánto se multiplican los riesgos de la vuelta cuando se queda hasta que cierran (mínimo 1) |
| `vueltas` | Las formas de volver: `id` (`vuelta.x`, su nombre en lang/), `precio` (en dinero de los paquetes; se cobra con el movimiento `movimiento.vuelta_noche`), `marca` (opcional: solo puede elegirla quien tiene esa marca; `tiene_auto` la pondrá el módulo de autos), `riesgos`: la probabilidad por noche de `hurto`, `asalto`, `caida` y `choque` (0 a 1) y, para su caja en la pantalla "¿Cómo vuelves?" (D8-E2c), `icono` (un emoji con su imagen en `Resources/Iconos`; opcional), `a_favor` y `en_contra` (listas de claves de texto: lo bueno y lo malo de volver así) |

En los eventos:

- `jugador.salir_de_noche('tarde')` suma una noche y deja pendiente el momento de la vuelta; `jugador.salir_de_noche('temprano')` solo suma la noche.
- Los momentos de la noche llevan `"fecha": "noche"` y pasan cuando algo espera al jugador: `jugador.noche_paso` es `'vuelta'` (elegir cómo vuelve) o lo que le pasó de vuelta (`'hurto'`, `'asalto'`, `'caida'`, `'choque'`).
- `jugador.volver_de_noche('vuelta.x')` paga la vuelta, la deja como costumbre y tira el azar de la partida con su riesgo: lo que pase queda como el paso siguiente. `jugador.puede_volver('vuelta.x')` dice si puede elegirla (tiene la marca y la plata). Cada momento de lo que pasó termina con `jugador.terminar_noche()`.
- La foto del carrete (D8-E2d-2, ideas 38, 64 y 65): si llegó bien y el país tiene `foto`, el paso es `'foto'`. Su momento ofrece `jugador.subir_foto_noche('todos')` (la ven todos, entra a tu huella y, si `jugador.jefe_ve_fotos`, tu jefe o jefa la ve y te respeta un poco menos: `NightRules.BossRespectLoss`, estimación), `jugador.subir_foto_noche('tuyos')` (solo tu gente) o `jugador.terminar_noche()` (te la guardas). `jugador.jefe_ve_fotos` dice si tienes jefe o jefa con edad para Instante.
- `jugador.denunciar('denuncia.x')` y `jugador.no_denunciar('denuncia.x')` anotan si puso la denuncia. Por pedido de Isaias quedan abiertas para el módulo de justicia: aquí no tienen consecuencias propias.
- `jugador.noches_del_mes` dice cuántas noches salió este mes (sirve para causas, como `causa.noches_afuera` del insomnio) y `jugador.en_horario('actividad.x')` cuántas veces por semana está esa actividad en su horario.

### El robo que te deja sin nada (D8-E2b)

Si te roban el celular, el momento del robo termina con `jugador.despues_del_robo()` (en vez de `terminar_noche()`): se tira el azar de si entran a tus apps (`fraude` dentro de `noche` en country.json: `probabilidad_descuidado` si te falta el bloqueo de pantalla o tienes las claves en el celular, `probabilidad_cuidado` si no) y, si entran, en minutos se llevan lo que pueden (`Night.FraudRules`): una transferencia (hasta `transferencia`), un crédito de consumo a tu nombre (`credito`, en `credito_meses` cuotas, si tu banco te lo da: queda como deuda y, si no la pagas, termina en DICOM), tus acciones de Mercado (si no tenías segunda clave) y plata de tu mamá (`familia`, pidiéndosela desde tu Mensajito). Si bloqueaste a tiempo (marca `bloqueo_a_tiempo`), solo alcanzan la primera transferencia.

```json
"fraude": { "probabilidad_descuidado": 0.5, "probabilidad_cuidado": 0.05, "transferencia": 480000, "credito": 2000000,
  "credito_meses": 36, "familia": 150000, "umbral": 35, "valor_unidad": 41340, "abogado": 450000, "deducible_celular": 155990,
  "seguro_celular": "servicio.seguro_celular", "seguro_banco": "servicio.seguro_banco", "causa": "causa.chile.fraude_bancario" }
```

- El paso siguiente es `'seguro'` si tiene contratado el seguro del celular (el momento termina con `jugador.despues_del_seguro()`), y después `'fraude'` si entraron a sus apps.
- Los cuidados son marcas: `cuidado_bloqueo`, `cuidado_claves`, `cuidado_segunda_clave` y `cuidado_respaldo` (este último lo usa la parte de las fotos). `jugador.descuidado` es true si falta el bloqueo o las claves.
- `jugador.reclamar_fraude()` sigue la ley del país: el banco devuelve todo y anula el crédito, salvo que te faltaran cuidados y te sacaran más que el `umbral` (35 UF en Chile): entonces devuelve hasta el umbral y alega culpa grave por el resto (`jugador.fraude_culpa_grave`). Ese resto lo decide la causa del juzgado (`causa`), con `jugador.pagar_abogado()`, `jugador.aceptar_fraude()`, `jugador.ganar_juicio_fraude()` (devuelven el resto) y `jugador.perder_juicio_fraude()` (devuelves lo que te habían devuelto). `jugador.no_reclamar_fraude()` deja todo como está.
- Para condiciones y textos: `jugador.fraude_pendiente`, `fraude_total`, `fraude_banco`, `fraude_credito`, `fraude_acciones`, `fraude_familia`, `fraude_devuelto` y `fraude_tenia_cuidado` (si cuando le robaron tenía al menos uno de los dos cuidados).
- Los seguros son servicios de `economia.servicios` (se pagan cada mes): `jugador.seguro_celular`, `jugador.seguro_celular_cubre` (lo tiene y denunció el robo: sin denuncia la compañía no paga), `jugador.cobrar_seguro_celular()` (paga el deducible y le dan otro), `jugador.seguro_banco` y `jugador.cobrar_seguro_banco(monto)` (devuelve lo que le quitaron en un asalto; sin seguro, nada). `jugador.tiene_acciones` dice si tiene algo en Mercado.

## Mensajito (chats/)

Mensajito es la app de mensajes del celular. **Nadie inventado escribe**: cada mensaje lo manda una persona real de la vida del jugador (su mamá, su pareja, un amigo que conoció en un evento, un ex), y solo si siente lo que el mensaje pide. Llega por algo que pasó en la vida del jugador (una línea de su diario, como su cumpleaños) o, de vez en cuando, porque esa persona se acordó de él. Los mensajes de un paquete van en `chats/*.json` (una lista):

```json
[
  { "id": "chat.madre.cumpleanos", "de": "madre", "al_anotar": ["diario.cumpleanos"], "carino_minimo": 30,
    "respuestas": [
      { "id": "chat.madre.cumpleanos.resp.te_quiero", "carino": 2 },
      { "id": "chat.madre.cumpleanos.resp.gracias" }
    ],
    "si_no_respondes": { "carino": -3 } },
  { "id": "chat.amigo.juntarse", "de": "amigo", "probabilidad": 0.04, "carino_minimo": 45, "condiciones": "jugador.edad >= 13",
    "respuestas": [ { "id": "chat.amigo.juntarse.resp.dale", "carino": 3 } ] }
]
```

| Campo | Qué es |
|---|---|
| `id` | Id estable: `chat.<quien>.<nombre>`. Es la clave del texto del mensaje en lang/ |
| `de` | Quién lo escribe: `madre`, `padre`, `pareja`, `hijo` (hijos e hijas), `amigo`, `colega`, `rival` o `ex`. Si hay varios (amigos, hijos), escribe cada uno que cumpla lo pedido; por una línea del diario, como mucho los 5 que más quieren al jugador |
| `al_anotar` | Líneas del diario **del jugador** que lo hacen llegar al final de esa semana |
| `probabilidad` | En vez de `al_anotar`: la probabilidad (0 a 1) de que cada persona lo escriba en una semana. Nadie escribe así si espera que le contesten, ni repite el mismo mensaje en medio año, ni manda más de uno por semana |
| `carino_minimo`, `carino_maximo` | Lo que la persona siente por el jugador (0 a 100). Con `carino_maximo` se escriben mensajes de alguien que se enfrió ("hace siglos que no sé de ti") |
| `rencor_minimo`, `rencor_maximo` | Igual con el rencor (el rival que manda una indirecta; el ex dolido no saluda) |
| `edad_minima`, `edad_maxima` | La edad de quien escribe (un hijo en el colegio, un hijo ya adulto). Nadie escribe antes de los 12 |
| `condiciones` | Opcional. Condición sobre el jugador (`jugador.trabaja`, `jugador.edad < 18`) |
| `condiciones_persona` | Opcional. Condición sobre quien escribe, con `persona`, por la vida real que tiene (D4c): `persona.en_que_anda == 'jubilado'` (tu mamá jubilada quiere conocer tu casa), `persona.en_que_anda == 'busca_pega'`, `persona.trabaja` (tu amiga con una pega del juego te avisa de una vacante), `persona.cumple_esta_semana` (te invita a su cumpleaños en su fecha real) |
| `veces_por_persona` | Opcional. Cuántas veces, como mucho, le manda esto una misma persona en toda la vida: una invitación a su cumpleaños no llega todos los años. Se cuenta aparte de los mensajes, que se borran al pasar de 15 |
| `respuestas` | Lo que el jugador puede contestar, cada una con su `id` (clave del texto) y cuánto cambia en quien escribió: `carino`, `confianza`, `respeto`, `rencor`. Con `efectos` (lenguaje de los eventos, con `persona` = quien escribió) pasa algo más al contestar así: `jugador.felicidad += 2` al ir al cumpleaños, `jugador.buscar_trabajo('busqueda.forma.contactos', persona)` al pedirle el dato de la vacante. Sin respuestas, el mensaje no espera nada (una cadena reenviada) |
| `comprobante` | Opcional (idea 56, D8-E2c). Una expresión con el monto de una transferencia: si da más de 0, el mensaje llega con el comprobante pegado como foto (el monto y el texto `<id>.comprobante` de lang/). Ej.: `"comprobante": "jugador.fraude_familia"` en el mensaje de tu mamá después del fraude |
| `formato` | Opcional (rediseño de Mensajito, 27-12-2026). Cómo llega el mensaje: `"texto"` (lo de siempre), `"voz"` (nota de voz: se ve su largo, calculado del texto, y lo que dice escrito debajo, porque nada depende solo del sonido) o `"foto"` (una foto de donde está quien escribe, con el texto debajo). Una nota de voz o una foto es para lo que en la vida real se manda así: tu mamá que te invita a almorzar por audio, un amigo que te manda una foto desde su casa |
| `foto` | Con `"formato": "foto"`, obligatorio: el lugar del barrio donde está quien escribe (`"lugar.barrio.casa_amigos"`). La foto es la escena 3D de ese lugar con esa persona |
| `si_no_respondes` | Lo que cambia si el jugador abrió la conversación y no contesta en 2 semanas (lo dejó en visto). Si nunca la abrió, a las 6 semanas el mensaje deja de esperar respuesta sin cambiar nada: avanzar no castiga |

Sin la app no llega nada, y lo que pasó antes de tenerla no llega después. Las conversaciones son una cuenta (como el correo): si pierde el celular, vuelven al tener la app otra vez. Unity las lee con `LifePresenter.Chats()` y `Chat(id)`, y contesta con `ReplyChat(id, respuesta)`.

### El grupo "Familia" (grupo/ y grupo_pedir/)

El jugador con Mensajito y al menos dos personas en su familia tiene el grupo "Familia" (familias F4c-2, ideas 34, 36, 37, 38 y 40; `Devices.FamilyGroupRules` y `FamilyGroupSystem`). Están con quien vive, su mamá y su papá aunque vivan en otra casa, la pareja que vive con cada uno, sus hermanos y sus hijos, desde los 12 años. **Como mucho un mensaje que pide respuesta cada 5 semanas**, ninguno mientras alguien espera, y el mismo nunca antes de dos años. Los plazos y cortes son decisiones de diseño (estimación).

`grupo/*.json` es una lista:

| Campo | Qué es |
|---|---|
| `id` | `grupo.<quien>.<nombre>`, la clave del texto |
| `de` | `madre`, `padre`, `padrastro` (la pareja que vive con tu mamá o tu papá), `hermano`, `abuelo` (si vive contigo), `pareja` o `hijo` |
| `al_anotar`, `probabilidad` o `fijar` | Uno de los tres: llega por una línea del diario del jugador, porque se acordaron (probabilidad por semana), o queda fijado arriba mientras se cumplan sus condiciones |
| `condiciones`, `condiciones_persona`, `veces` | Como en `chats/`; `veces` es el tope en toda la vida |
| `encuesta` | Votan todos. Va quien es de la casa o hijo de quien invita y no le guarda rencor; su ex no va. Sus respuestas llevan `voto`: `si` o `no` |
| `foto_despues` | Después llega la foto en 3D con los que votaron que sí (texto `<id>.foto`) |
| `reenviado` | Se dibuja como cadena reenviada muchas veces |
| `respuestas` | `id`, lo que siente quien escribió (`carino`, `confianza`, `respeto`, `rencor`), lo que cambia en el jugador (`animo`, `energia`) y `contesta` (quien escribió responde al tiro con `<id>.contesta`). Cada una tiene algo bueno y algo malo (lo revisa una prueba) |
| `si_no_respondes` | Lo que siente si el jugador lo dejó en visto: con el botón, o si abrió el grupo y pasaron 2 semanas. Si nunca lo abrió, nadie se enoja |

Un mensaje con `fijar` necesita también el texto `<id>.cambiado`, que se ve (con el de siempre tachado) mientras rige un cambio de fin de semana.

`grupo_pedir/*.json` son los motivos para pedirle el cambio a quien fijó el horario: `id` (`grupo.pedir.<motivo>`), `condiciones`, `cumple_amigo` (solo si un amigo de verdad cumple años en las próximas 4 semanas; el texto lo nombra con `{amigo}`) y `respuestas`, en orden: contesta la primera que calce con `carino_minimo`, `rencor_maximo` y `semanas_desde_cambio`. `acepta` cambia el fijado. La última es siempre el "no". Cada motivo tiene dos textos: `<id>` es lo que escribes en el grupo y `<id>.corta` es el motivo solo, para el botón.

### Escribir tú primero (escribir/)

El jugador también puede escribirle primero a la gente de su vida ("Nuevo chat"). Lo que puede escribirle a cada uno va en `escribir/*.json` (una lista). **La otra persona contesta según lo que siente por él**, en vivo (con el tiempo parado): al tiro le llega la primera respuesta cuyo cariño y rencor calcen con lo que esa persona siente; si ninguna calza, lo deja en visto. A una misma persona se le escribe primero una vez por semana.

```json
[
  { "id": "escribir.madre.como_estas", "para": "madre", "condiciones": "jugador.edad >= 12",
    "respuestas": [
      { "id": "escribir.madre.como_estas.resp.feliz", "carino_minimo": 40, "rencor_maximo": 50, "carino": 2 },
      { "id": "escribir.madre.como_estas.resp.seca", "rencor_maximo": 70, "carino": 1 }
    ] }
]
```

| Campo | Qué es |
|---|---|
| `id` | Id estable: `escribir.<quien>.<nombre>`. Es la clave del texto que manda el jugador |
| `para` | A quién se le puede escribir: los mismos roles que `de` en `chats/` |
| `carino_minimo`, `carino_maximo`, `rencor_minimo`, `rencor_maximo` | Opcionales. Lo que debe sentir esa persona para que el jugador piense en escribirle eso (pedir perdón solo si hay rencor) |
| `edad_minima`, `edad_maxima` | La edad de la otra persona |
| `condiciones` | Opcional. Condición sobre el jugador |
| `respuestas` | Obligatorio, al menos una. En orden: gana la primera cuyo `carino_minimo/maximo` y `rencor_minimo/maximo` calcen con lo que siente; su `id` es la clave del texto de la respuesta y `carino`, `confianza`, `respeto`, `rencor` lo que cambia en esa persona. Si ninguna calza, lo deja en visto (no cambia nada) |

No se puede escribir a quien espera que le contestes, ni dos veces sin respuesta, ni repetir lo mismo en medio año, ni mientras hay un evento por decidir. Unity las lee con `LifePresenter.ChatContacts()` y `Chat(id).Openers`, y escribe con `WriteChat(id, idDelMensaje)`.

## Instante (instante/)

### Después del robo (D8-E2d-3)

Ideas 45 y 43, aprobadas por Isaias el 14-12-2026:

- **"No soy yo, me robaron"** (idea 45). Si entraron a tus apps sin que bloquearas a tiempo y tu mamá tiene plata, la plata de tu mamá no se va al tiro: el paso de la noche queda en `'aviso'` (`FraudRules.WarnStep`). Su momento ofrece `jugador.avisar_robo('todos')` (nadie le transfiere al ladrón), `jugador.avisar_robo('mama')` (tu mamá se salva, pero el ladrón le escribe a tu amigo más cercano y le transfiere) o `jugador.avisar_robo('despues')` (tu mamá le transfiere, como antes). Después sigue el seguro o el fraude.
- **Tu celular a la venta** (idea 43). Las opciones del robo plantan `semilla.chile.noche.celular_venta`; al despertar, tu celular aparece en un grupo de ventas de Instante. `jugador.buscar_celular('carabineros')` o `jugador.buscar_celular('solo')` tiran el azar con `venta_recupera_carabineros`, `venta_recupera_solo` y `venta_asalto_solo` (dentro de `fraude` en country.json, estimaciones): el paso queda en `'celular_recuperado'`, `'celular_perdido'` o, si te juntaste solo, `'asalto'`.
- **Fotos filtradas** (D8-E2d-3b, ideas 69 y 71). Las opciones del robo plantan también `semilla.chile.noche.cuenta_entrada`, que solo despierta si tu celular no tenía clave y tienes Instante: te avisan que entraron a tu cuenta. Si no cambias la clave se planta `semilla.chile.noche.fotos_filtradas` (una cuenta falsa con tus fotos) y, si no haces nada, `semilla.chile.noche.rumor_pega`, cuyo momento ofrece `jugador.rumor_en_la_pega()` (cada colega te respeta un poco menos, `NightRules.RumorRespectLoss`). La pantalla del robo dice dónde se vio tu celular por última vez (idea 68).
- **Tu barrio de noche** (D8-E2d-4, idea 46). No lleva datos nuevos: `LifePresenter.NightNeighborhood()` cuenta en el diario las líneas `diario.<país>.noche.hurto`, `.hurto_billetera` y `.asalto` desde tu última mudanza (`diario.vivienda.mudanza` o `diario.casa.mudanza`). Con dos o más, Dónde vives muestra el lugar de la última (el `lugar` del momento de la noche que escribe esa línea, en 3D), cuántas veces y cuándo, y lo que puedes hacer: volver en la forma pagada con menos riesgo de robo de `noche.vueltas` (con su precio de hoy) si es más segura que tu costumbre, y mirar otro barrio. Caerse no cuenta.
- `jugador.gastar_tiempo_libre(n)` gasta tiempo libre de este mes (ir a Carabineros). Pon también `jugador.tiempo_libre >= n` en las condiciones de la opción, para que la carta muestre el reloj.
- Un evento puede llevar `"app"` (`"app.instante"`): la carta muestra el logo de esa app en vez del sello del lugar.

Instante es la app de fotos del celular. **Nada se inventa**: cada foto nace de algo que le pasó al jugador (una línea de su diario: se tituló, abrió un negocio, se fue a vivir con su pareja) y queda lista para subir durante 4 semanas. El jugador decide si la sube, con cuál de sus tres textos (o sin texto) y quién la ve: "Todos" o solo su gente. No hay seguidores desconocidos: le dan me gusta las personas reales de su vida durante las dos semanas siguientes, más probable de quien más lo quiere y nunca de quien le tiene mucho rencor. Si la foto es solo para su gente, la ven su familia, su pareja y sus amigos; si es para "Todos", también sus colegas, su jefatura, sus compañeros, sus vecinos y sus ex. La cuenta se tiene desde los 13 años (lo que piden las apps de fotos por la ley COPPA). Las fotos de un paquete van en `instante/*.json` (una lista):

```json
[
  { "id": "foto.fiesta_bienvenida", "al_anotar": ["diario.universidad.fiesta_mechones"],
    "textos": ["foto.fiesta_bienvenida.texto.1", "foto.fiesta_bienvenida.texto.2", "foto.fiesta_bienvenida.texto.3"],
    "pesa_en_entrevista": true }
]
```

- `id`: empieza con `foto.` y es también la clave del texto que dice qué se ve en la foto.
- `al_anotar`: las líneas del diario que dejan la foto lista (obligatorio). Si la línea es de una carrera o de un país, la foto va en el paquete de esa carrera o país.
- `textos`: exactamente tres claves distintas, los textos que el jugador puede elegir.
- `lugar` (opcional): el lugar de la escena 3D que sale en la foto (`lugar.bar`). Con él la foto se ve en 3D en el feed y en la carta del momento, con tu amigo más cercano.
- `comentarios` (opcional): por rol (`madre`, `padre`, `pareja`, `amigo`), la clave del comentario que deja esa persona si le dio me gusta. Se muestran hasta tres.
- Una foto que solo nace de la noche (`foto` en `noche` del país) puede ir sin `al_anotar`.
- `pesa_en_entrevista`: si es de las fotos que una empresa mira con malos ojos cuando revisa las redes de quien postula (una fiesta). Las que ven "Todos" y no están archivadas forman "tu huella" en el perfil. Si tienes al menos una en tu huella, la probabilidad de que te llamen a una entrevista (por cualquier forma de buscar pega) se multiplica por 0,6: el 70 % de las empresas revisa las redes de quien postula y el 57 % de esas encontró algo que la hizo no contratar (CareerBuilder y The Harris Poll, 2018; `InstanteSystem.HiringFactor`).

## Llamadas del celular (llamadas/)

Las preguntas de la mini entrevista por teléfono (D15-3e). Cuando una empresa del portal te llama y contestas, quien llama hace tres preguntas que salen de tu vida: la 1 es de tipo `motivo` (por qué esa empresa), la 2 de tipo `error` (un error que cometiste y qué aprendiste) y la 3 es una pregunta de un ramo que cursaste en la carrera del aviso o de tu título (de `preguntas/`, como en Estudiar; si dominabas el ramo, lo recuerdas y se descarta una alternativa mala). Quien no cursó ningún ramo con preguntas recibe una de tipo `general`. Lo que respondes suma puntos a la entrevista (10 = 10 % más de quedar, como en `jugador.dar_entrevista(puntos)`); acertar el ramo suma 6. Cada archivo es una lista:

```json
[
  { "id": "llamada.pregunta.error", "tipo": "error", "respuestas": [
      { "id": "llamada.respuesta.error.ramo_reprobado", "puntos": 6, "al_anotar": ["diario.estudios.ramo_reprobado"] },
      { "id": "llamada.respuesta.error.chico", "puntos": 2 },
      { "id": "llamada.respuesta.error.ninguno", "puntos": -6 } ] }
]
```

| Campo | Qué es |
|---|---|
| `id` | `llamada.pregunta.<nombre>`; es la clave de lo que pregunta quien llama |
| `tipo` | `motivo`, `error` o `general` (en la llamada); `presencial` o `renta` (en la entrevista en la oficina; las de `renta` llevan `alza` en cada respuesta) |
| `respuestas` | Cada una con su `id` (`llamada.respuesta.<nombre>`, la clave de lo que dice el jugador; `<id>.pista` es su pista corta, opcional) y sus `puntos` |
| `rasgo` | Opcional: un rasgo (`apertura`, `responsabilidad`, `extraversion`, `amabilidad`, `neuroticismo`) que suma (rasgo - 50) / 10. Quien es responsable de verdad leyó bien el aviso |
| `azar` | Opcional: cuánto puede variar según quien escucha (suma un número entre -azar y +azar) |
| `al_anotar` | Solo en `error`: las líneas del diario que son ese error. **Nada se inventa:** la respuesta solo se ofrece si al jugador de verdad le pasó; se ofrecen hasta dos, las más recientes, más las que no tienen `al_anotar` (de 2 a 2) |

**Entrevista en la oficina (D15-3f, `Economy.JobMeetingRules`):** si la llamada sale bien en un aviso que pide experiencia o título (una carrera, o un oficio con un cargo sobre el de entrada), no hay oferta en la llamada: te citan a la oficina la semana siguiente, un día hábil entre 9:00 y 17:00 (`diario.busqueda.citacion` → correo). Te entrevista quien sería tu jefa o jefe (rol `entrevistador` en `con` y en los mensajes; si aceptas, queda de jefatura en tu equipo). Ese día pasa el momento `evento.busqueda.entrevista_presencial` en `lugar.entrevista` (la sala de reuniones 3D): entrar o no ir; si pasan dos semanas sin ir, se pierde (`diario.busqueda.falto_entrevista`). Adentro hay tres preguntas: una de tipo `presencial`, la de un ramo (o `general`) y, si el aviso dice el sueldo, una de tipo `renta` (la pretensión de renta), cuyas respuestas llevan `alza` (0,10 = pedir 10 % sobre el aviso; se muestra el monto). La probabilidad de quedar parte de `exito_presencial` de la búsqueda del país (si no, de `exito_entrevista`) y suma los puntos. Si quedas, en empresas con `"oferta_en_persona": true` en `tamanos_empresa` (micro y pequeña) te la ofrecen ahí mismo (aceptar, pensarlo o pedir más, que se responde en la sala); en las demás llega una carta oferta por correo (`diario.busqueda.carta_oferta`, adjunto `documento.carta_oferta` con el sueldo, el líquido de la ley del país, el contrato y quién firma), y pedir más se responde por correo (`diario.busqueda.carta_respuesta`). El sueldo de la oferta es el del aviso más lo que pediste.

La app Llamadas (`app.llamadas`, de fábrica en todo celular) guarda las últimas 30 llamadas: quién, de qué empresa, cuándo y si fue contestada, perdida o devuelta.

## Flechazo (flechazo/)

Flechazo es la app de citas del celular, desde los 18 años (lo que piden las apps de citas). Un amigo te la recomienda (`evento.celular.flechazo`) o se instala con `jugador.instalar_app('app.flechazo')`. Cada semana llegan 7 perfiles de gente de tu ciudad, del género y las edades que eliges en la app. Muestran lo que muestra una app de verdad: nombre, edad, en qué anda (con los mismos datos reales de empleo de `trabajo_de_la_gente`), comuna, qué busca, tres gustos y su foto; su carácter, su salud y su plata no se ven. **Un perfil no es nadie del mundo hasta que hay match**: si le gustas, nace la persona con esos mismos datos y su misma cara, y queda en Tu gente como "Match de Flechazo". Conversan en la app sobre sus gustos; lo que contestas le suma o le resta cariño. Después la invitas a un café, unas cervezas o caminar por un parque: contesta en unos días según cuánto le gustas y, si dice que sí, la cita es la semana siguiente. Si nadie escribe en una semana, el match se enfría.

**Con datos reales** (`Devices.FlechazoRules`): la probabilidad de que te dé me gusta de vuelta parte de cuántos me gusta da la gente de su sexo (hombres 43 %, mujeres 14 %: Universidad de Michigan, 2025, usuarios de Tinder) y cambia con lo que muestra tu perfil: tu apariencia comparada con la suya (Bruch y Newman, 2018), tu edad (las mujeres reciben más interés a los 18 y baja hasta los 60; los hombres suben hasta los 50: el mismo estudio), tu título y tu pega (pesan 2,5 veces más en los hombres: 1,8 millones de usuarios de 24 países), tus fotos de Instante (3 o más suben 37 % a las mujeres) y los gustos en común. Después del match, un hombre escribe primero a una mujer el 79 % de las veces, y el primer mensaje tiene respuesta el 53 % si se lo escribe un hombre a una mujer y el 42 % al revés (Zhang y Yasseri, 2016); si no te contestan, te dejan en visto y el match se enfría. Tu salud y tu plata no salen en el perfil. Cuánto pesa cada punto de apariencia, la pendiente de la edad, el peso del título y la pega, el de los gustos en común y cuándo dice que sí a una cita son **estimaciones sin fuente**, marcadas en el código.

Los gustos de un paquete van en `flechazo/*.json` (una lista):

```json
[
  { "id": "gusto.trekking", "icono": "⛰️", "actividad": "actividad.deporte",
    "pregunta": "gusto.trekking.pregunta",
    "respuestas": [
      { "texto": "gusto.trekking.resp.1", "carino": 8 },
      { "texto": "gusto.trekking.resp.2", "carino": 4 },
      { "texto": "gusto.trekking.resp.3", "carino": -4 }
    ] }
]
```

- `id`: empieza con `gusto.` y es también la clave de su nombre.
- `icono`: el emoji que va junto al nombre (su PNG de Twemoji va en `unity/Assets/MistakesLife/Resources/Iconos`).
- `actividad`: opcional. Quien la hace en su horario tiene este gusto, y los gustos en común suben la probabilidad de match.
- `pregunta`: lo que te pregunta un match sobre este gusto. `respuestas`: exactamente tres, con cuánto cariño suma o resta cada una.

La cita es un momento con `"fecha": "cita_flechazo"`, `"con": "flechazo"` y el `lugar` donde la invitaste (`lugar.barrio.cafe`, `lugar.barrio.bar` o `lugar.barrio.parque`), que se elige con `jugador.lugar_cita_flechazo == 'lugar.barrio.cafe'`. Sus opciones llaman a `jugador.terminar_cita_flechazo()`: se conocieron en persona y se anota `diario.flechazo.primera_cita`, que hace que te escriba por Mensajito (`"de": "flechazo"`: la persona de tu última cita de Flechazo). Si la cita no alcanza a pasar en tres semanas, se pierde.

## MiTubo (mitubo/)

MiTubo es la app de videos del celular (parte 1, la gratis: bocetos v3 aprobados por Isaias el 11-12-2026, https://claude.ai/artifact/WacP9yAFWyrTnQEroVPCps). Llega con el primer celular. **Ver es libre a cualquier edad**; desde los 13 años, con cuenta, se da me gusta, se suscribe, comenta y comparte por Mensajito; desde los 18, se apoya con plata. Crear tu canal viene con el paquete Creador de contenido (ver "Tu canal y crear" abajo): sin paquete, el botón "Crear tu canal" avisa una sola vez y desaparece.

**Los videos de tu gente son de personas reales del juego** (`Devices.MiTuboSystem`): a cada persona de tu vida que ve lo que subes a Instante para "Todos" se le mira una vez, al cumplir 13 años o al conocerla, si tiene canal (12 % antes de los 25, 6 % hasta los 40, 3 % hasta los 60, 1 % después: **estimación**, no hay cifra pública). Su canal elige el tema que más le interesa (su carrera y su carácter) y sube un video cada cinco semanas más o menos; cada video junta sus vistas en cuatro semanas, con me gusta (2-6 % de las vistas) y comentarios (0,3-1 %) (**estimaciones**). Casi todos los canales son chicos (Bärtl 2018: 3 % de los canales se lleva el 85 % de las vistas). Lo que haces en su video le llega: me gusta +1 de cariño, suscribirte +2, compartirlo +2 (y una vista), apoyarlo +4 y +1 de confianza (le llega el 70 %, como en Super Thanks). Comentar tiene tres formas: apoyar (+3 de cariño), bromear (se ríe si te tiene 55 o más de cariño; si no, +3 de rencor) o dar un consejo (lo agradece si confía en ti 55 o más o es muy amable; si no, +3 de rencor). La respuesta queda guardada tal como te la dio.

Los videos de desconocidos son de canales inventados (nombres propios, nada parecido a canales reales). La portada del mes se arma con lo que te interesa: tu carrera (+3), tu carácter (+1) y lo que ya miraste (+1 cada 5 videos, hasta +4); sale igual cada vez que entras en el mes.

Un paquete trae sus categorías, canales de desconocidos, videos para tu gente y comentarios en `mitubo/*.json`:

```json
{
  "categorias": [ { "id": "mitubo.cat.finanzas", "icono": "📊", "carreras": ["carrera.contabilidad"], "rasgo": "responsabilidad" } ],
  "canales": [ { "id": "mitubo.canal.plata_clara", "categoria": "mitubo.cat.finanzas", "suscriptores": 90000,
    "videos": [ { "id": "mitubo.video.plata_clara.presupuesto", "minutos": 12, "vistas": 64000 },
                { "id": "mitubo.video.plata_clara.ahorro", "minutos": 1, "vistas": 800000, "corto": true } ] } ],
  "videos_gente": [ { "id": "mitubo.gente.finanzas.primer_sueldo", "categoria": "mitubo.cat.finanzas", "minutos": 8 } ],
  "comentarios": [ { "id": "mitubo.comentario.gente.1" },
                   { "id": "mitubo.comentario.finanzas.feo", "categoria": "mitubo.cat.finanzas", "feo": true } ]
}
```

- Los ids empiezan con `mitubo.cat.`, `mitubo.canal.`, `mitubo.video.`, `mitubo.gente.` y `mitubo.comentario.`, y son también la clave de su texto. El nombre del canal de alguien de tu gente es `mitubo.nombre_canal.<tema>` con su nombre (`{0}`).
- `rasgo`: opcional, uno de `apertura`, `responsabilidad`, `extraversion`, `amabilidad`, `neuroticismo`.
- Todo tema necesita videos para tu gente y al menos un comentario amable de desconocidos. Los comentarios sin `categoria` son los de tu gente; `feo` marca uno feo (sale con ⚠); `"spam": true` (sin categoría) marca propaganda o estafa, que solo sale en los videos del jugador.
- Los montos para apoyar van en el país: `"mitubo": { "aportes": [1000, 2000, 5000] }` en `economia` (pesos de hoy, se reajustan con los precios).

### Tu canal y crear (parte 2, paquete Creador de contenido)

Con el paquete Creador de contenido (US$3,99, se compra afuera de la vida: `LifeSession.OwnedPacks` con `paquete.creador`) y cuenta (13+), el jugador abre su canal con uno de tres nombres (`mitubo.nombre_canal.propio` y los de sus dos temas favoritos, con `{0}` = su nombre) y graba en 5 toques (`Devices.MiTuboStudioRules`): categoría → carta de idea → largo y con quién → miniatura → título (honesto, con gancho o clickbait) y publicar. Grabar gasta tiempo libre del mes: corto 1, largo 2, serie de 3 partes 4. Los cortos se descubren con 5 videos, las series con 3 videos seguidos del mismo tema, colaborar (grabar con gente de tu vida que tiene canal) con 100 suscriptores, y una combinación de tema y compañía queda con ★ cuando a un video le va mejor que a los anteriores (+0,1 de calidad la próxima vez). Quien sale contigo tiene que tenerte 35 o más de cariño (si no, no quiere salir); grabar juntos sube 2 de cariño a los dos. Anuncios solo desde los 18. "Esperar a fin de mes" deja el video programado para la última semana del mes. La racha cuenta los meses seguidos con al menos un video. Las vistas salen de lo que llega (40 + 12 % de tus suscriptores), los clics (título y miniatura), lo que se busca y la competencia de la idea, la calidad (sabes del tema +0,2, te sale natural +0,1, sale alguien +0,1), el largo (un corto se ve tres veces más) y la suerte; uno de cada cien se hace viral (×20). Todo **estimación** del juego. Las metas del programa de socios (1.000 suscriptores y 4.000 horas vistas en 12 meses) se muestran desde ya; cobrar llega en la parte 5. `jugador.tiene_canal` dice si abrió su canal (la escena muestra el trípode con aro de luz, `escena.casa.tripode_aro`).

Cada categoría trae sus cartas de idea en `ideas` (al menos una que no pida a nadie), y puede cerrarse con `abrir` (una condición) y `abrir_texto` (la clave de cómo se abre):

```json
{
  "categorias": [ { "id": "mitubo.cat.deporte", "icono": "🏃", "abrir": "jugador.en_horario('actividad.deporte') >= 2", "abrir_texto": "mitubo.cat.deporte.abrir" } ],
  "ideas": [ { "id": "mitubo.idea.cocina.receta_abuela", "categoria": "mitubo.cat.cocina", "con": "familia", "se_busca": 4, "competencia": 3, "riesgo": "privacidad" } ]
}
```

- El id empieza con `mitubo.idea.` y es la clave del texto de la idea; también lleva `<id>.detalle` y sus tres títulos `<id>.titulo.0` (honesto), `.1` (con gancho) y `.2` (clickbait).
- `con`: opcional, `familia`, `pareja` o `amigo` (sale quien de ese tipo más te quiere; si no tienes a nadie así, la carta no sale).
- `se_busca` y `competencia`: de 1 a 5 (3 si faltan). `riesgo`: opcional, `privacidad` o `conocido` (por ahora es un timbre en la carta; sus consecuencias llegan en la parte 6).

### Después de subir (parte 3)

Lo que pasa con tus videos ya publicados vive en `Devices.MiTuboAfterRules` y se guarda en cada video (`MiTuboOwnVideo.Thread` con los comentarios que importan y `News` con los avisos; desde la versión 120). La primera semana lo ve tu gente que te quiere (cariño 45 o más; más probable cuanto más te quiere) y la mitad comenta con un comentario de tu gente; quien más te quiere de tu familia (60 o más) a veces lo comparte en el grupo de la familia (5 a 20 vistas más) y te escribe por Mensajito (`mitubo.tu_video.compartio.chat`); tu jefatura a veces lo ve y te escribe (`mitubo.tu_video.jefe.chat`; lo que eso trae llega con los riesgos, parte 6). Después comentan desconocidos (uno cada 200 vistas, hasta 6 guardados: 18 % feos, 10 % propaganda; el troll que no bloqueaste vuelve 3 de cada 10 veces), con mil vistas a veces te comenta un canal más grande del tema (`mitubo.tu_video.canal.1-3`), y la primera vez que un video llega a 100, 1.000, 10.000... vistas sale una meta (`meta.<vistas>` en `Found`). Todo **estimación** del juego.

El jugador modera: corazón (+1 de cariño la primera vez a alguien de tu gente), fijar (uno por video), responder una vez (`gracias`, `bromear`, `contar` a lo amable; `calma` o `devolver` a lo feo: devolver trae 10 % más de vistas pero se van 2 suscriptores), borrar (si es de tu gente, se da cuenta: −3 de cariño) y bloquear a un desconocido (se borran sus comentarios y no vuelve). Si nadie lo vio, lo puede mandar por Mensajito (`mitubo.tu_video.compartir`; quien te quiere lo ve y comenta) o cambiar la miniatura una vez mientras junta vistas. Las estadísticas (`LifePresenter.MiTuboOwnVideo`): de cada 100 a las que se lo mostró la app, cuántas entraron (3,5 por lo que atraen título y miniatura, ±20 %; la mitad de los canales está entre 2 y 10 según la ayuda de YouTube), la curva de cuántos siguen viendo, de dónde llegaron, edades, tus últimos 10 videos y las metas del programa de socios. Los avisos nuevos suman al globo de MiTubo y bajan como aviso del celular.

### El directo (parte 4)

Las reglas viven en `Devices.MiTuboLiveRules` y el directo en curso (o su resumen) en `MiTuboStudio.Live`; se guarda desde la versión 128. Un directo son 12 ratos de 6 minutos: en cada uno llega una línea al chat. Todo sale de la vida y del número del directo, así que la misma vida lo repite igual.

- **Requisitos reales:** desde los 16 años; antes, con un adulto de tu familia en cámara. Para recibir aportes: 18 años, 500 suscriptores, 3 videos en 3 meses y 3.000 horas vistas en 12 meses. Al jugador le queda el 70 %.
- **Estimaciones del juego:** cuánta gente entra (tu gente que te quiere, un 6 % de tus suscriptores y curiosos), cuántos se suscriben, qué tan seguido llega un aporte, un pesado o un canal que te manda gente.
- **Resolver algo** (`AskTroll`, `AskStreet`) detiene el chat hasta que el jugador responde. Mostrar tu calle trae más gente, le baja la confianza a tu familia que estaba mirando y trae más pesados a los directos siguientes.
- **La encuesta** deja una idea pedida (`Asked`): su carta lo dice y ese video llega a un 25 % más de gente.
- **Si el tiempo avanza** con un directo abierto, se termina solo y queda como video (`MiTuboOwnVideo.Form` = `directo`).

El precio del micrófono que sirve de meta va en `economia.mitubo.microfono` del país, en plata del año de referencia; sube con los precios. Chile: $79.990 (un micrófono USB de tienda, oferta vista el 27-12-2026). Argentina: $64.500 (referencia de un micrófono de mano de agosto de 2026: es una estimación).

Textos en `lang/mitubo`: `mitubo.cat.<tema>.vivo` (el título del directo), `mitubo.vivo.gente.1` a `10`, `mitubo.vivo.publico.1` a `12` y `mitubo.vivo.aporte.1` a `5`. Si agregas más, sube `PeopleTexts`, `FanTexts` o `SupportTexts`.

## La bolsa: Mercado (economia.bolsa)

Mercado es la app de inversiones del celular, desde los 18 años (la edad para abrir una cuenta en una corredora). La bolsa de cada país va en `economia.bolsa` de su `country.json`; si falta, el país no tiene bolsa. **Las empresas de la bolsa son empresas del mundo**: al abrirse la bolsa se crean como empresas grandes (o se toma la que ya existía con ese nombre), contratan gente de las carreras que dicen, salen en los avisos de Vacante y no quiebran ni cambian de tamaño como las demás (les pasa lo de la bolsa). Su gerente general es una persona del juego que aparece la primera vez que alguien la mira (`StockMarketRules.ManagerFor`) y deja el cargo a los 65, si se va o si muere. El Banco Nacional de la bolsa es el mismo banco donde abres tu cuenta.

**La app en el celular.** Mercado (`app.mercado`) no se instala: aparece sola en el celular cuando tienes la edad de `edad_minima` y tu país tiene bolsa (`StockMarketRules.HasApp`). Para comprar hace falta una cuenta en el banco. Lo que muestra sale de `LifePresenter.Mercado()`, `MercadoCard(id)` y `MercadoQuote(id, cuántas, comprar)`; sus frases van en `ui.mercado.*` (`packs/base/lang/mercado`). Cada instrumento y cada rubro lleva su `icono` (emoji) con su PNG en `unity/Assets/MistakesLife/Resources/Iconos` (la prueba `TodoLoQueSeTransaYCadaRubro_TieneUnIconoConSuImagen` avisa si falta).

```json
"bolsa": {
  "edad_minima": 18,
  "abre_minuto": 570, "cierra_minuto": 960, "cierra_minuto_verano": 1020, "meses_verano": [1, 2, 3, 10, 11, 12],
  "comision": 0.005, "iva_comision": 0.19,
  "semana_dividendo": 19,
  "vigencia_orden_semanas": 4,
  "parte_en_bolsa": 0.3,
  "indice_inicial": 1000,
  "fases": [
    { "fase": "economia.ciclo.normal", "retorno_real": 0.06, "volatilidad": 0.16 },
    { "fase": "economia.ciclo.crisis", "retorno_real": -0.2, "volatilidad": 0.35, "caida_al_entrar": 0.14 }
  ],
  "rubros": [ { "id": "bolsa.rubro.bancos", "icono": "🏦" } ],
  "instrumentos": [
    { "id": "accion.chile.banco_nacional", "tipo": "accion", "nemotecnico": "NACIONAL", "rubro": "bolsa.rubro.bancos", "icono": "🏦",
      "empresa": "banco.chile.nacional", "carreras": ["carrera.contabilidad", "carrera.software", "oficio.vendedor"],
      "precio_inicial": 115, "beta": 0.9, "volatilidad": 0.15, "dividendo": 0.055 },
    { "id": "dolar.chile", "tipo": "dolar", "nemotecnico": "USD", "rubro": "bolsa.rubro.fondos", "precio_inicial": 950,
      "beta": -0.3, "volatilidad": 0.1, "retorno_real_propio": -0.02, "dividendo": 0, "impuesto_unico": false }
  ]
}
```

- Horario: `abre_minuto` y `cierra_minuto` son minutos del día (570 = 9:30); en los `meses_verano` cierra a `cierra_minuto_verano`.
- `comision` es lo que cobra la corredora por compra o venta (parte del monto) y se le suma `iva_comision`.
- Cada semana tiene cinco días de bolsa. Se guardan los cierres de los últimos 23 días (un mes de bolsa más el de antes) y de los últimos 52 viernes, para los gráficos de semana, mes y año de Mercado. Cada día la bolsa se mueve según la fase del ciclo económico del país (`retorno_real` al año sobre la inflación y `volatilidad` anual) y el primer día de una fase cae `caida_al_entrar` de una vez. Cada instrumento sube con la inflación del país más su `retorno_real_propio`, sigue a la bolsa según su `beta` (negativa = al revés, como el dólar) y se mueve además por su cuenta (`volatilidad`).
- `vigencia_orden_semanas`: cuántas semanas espera una orden con precio límite (`StockMarketRules.PlaceOrder`). Al comprar, se cumple al cierre del primer día de bolsa en que el precio baja a tu precio o menos; al vender, cuando sube a tu precio o más (`FillOrders`, después de mover la semana). La plata no se aparta: se cobra el día que se cumple. Si ese día no hay plata o ya no tienes las acciones, se anula; si pasa su plazo, vence. Cada caso anota `diario.bolsa.orden_cumplida`, `diario.bolsa.orden_anulada` o `diario.bolsa.orden_vencida`, que llegan como correo de la corredora. Hasta 10 órdenes esperando a la vez; en la app el precio se elige en pasos de 1 % sobre o bajo el de hoy (hasta 30 %).
- `hechos`: lo que les puede pasar a las empresas (solo acciones) y mueve su precio el día que lo informan, como un hecho esencial a la CMF. Cada uno lleva `id` (`bolsa.hecho.*`, que es también la clave de su título; su noticia va en `<id>.noticia` con `{0}` = la empresa), `semanas` del año en que puede pasar (vacío: cualquiera; los resultados salen en las semanas antes de los plazos de la CMF), `probabilidad` por empresa y por semana, `probabilidad_fases` (otra probabilidad en recesión o crisis) y `efecto_min`/`efecto_max` (lo que salta el precio ese día). A cada empresa le pasa a lo más uno por semana. Se guardan los del último año con cuánto cambió el precio ese día y quedan como marcas numeradas en los gráficos de su ficha, con la lista "Lo que pasó". El dividendo (`bolsa.hecho.dividendo`) y el cambio de gerente general (`bolsa.hecho.gerente`) también quedan marcados. A quien tiene acciones de la empresa le llega `diario.bolsa.hecho` (correo de la corredora), salvo por el dividendo, que tiene su propio correo.
- El desplome: el primer día de una fase con `caida_al_entrar` la bolsa entera queda marcada (`bolsa.hecho.desplome`, en el gráfico del índice). Si tienes algo en la bolsa, ese mes pasa el momento con `"fecha": "desplome_bolsa"` (en tu pieza), cuyas opciones usan `jugador.reaccionar_desplome('aguantar' | 'vender' | 'comprar')`: vender vende todo a precio de mercado y retira tus órdenes de venta; comprar compra el `fondo_indice` del país con la parte `compra_en_desplome` de tu plata. Cada una anota `diario.bolsa.desplome.aguante`, `.vendi` o `.compre`, que tu gente comenta por Mensajito.
- Los datos (`"datos"` en `bolsa`): los hechos se deciden una semana antes (`StockMarket.Upcoming`). Cada semana, alguien de tu gente (pareja, mamá, papá, hijo, amigo o colega, mayor de edad y con `carino_minimo` de cariño) que trabaja en una empresa a la que la semana siguiente le pasa algo te lo cuenta con probabilidad `adentro`; si no, un amigo te pasa un rumor con probabilidad `rumor_semana`, que es verdad con `rumor_cierto`. Cada dato anota `diario.bolsa.dato.adentro_sube`, `.adentro_baja`, `.rumor_sube` o `.rumor_baja`, y quien te lo contó te escribe por Mensajito con `"de": "dato_bolsa"` (en el texto, `{empresa}` es la empresa del dato). Si compras (o vendes) con un dato de adentro y ganas, la CMF lo nota con `cmf_probabilidad`: a las `cmf_oficio_semanas` anota `diario.bolsa.cmf_oficio` y a las `cmf_multa_semanas` cobra `cmf_multa_veces` lo que ganaste (`movimiento.multa_cmf`) y anota `diario.bolsa.cmf_multa`.
- La junta (`"junta"` en `bolsa`, Mercado parte 4a): cada año, en la semana `semana` (Chile: 16, abril), todas las acciones hacen su junta ordinaria y queda el hecho `bolsa.hecho.junta` en su gráfico (sin correo de hecho esencial: la junta tiene el suyo). `aviso_semanas` antes, al jugador que tiene acciones le llega la citación (`diario.bolsa.junta.citacion`) con el dividendo que propone el directorio (el precio de ese día por `dividendo`). Vota desde Mercado (dividendo a favor, en contra o abstención; directorio a la persona independiente o a la lista del controlador) o no vota. En la junta se cuentan sus votos con las acciones que tiene ese día (cada acción es un voto: `acciones_emitidas` de cada acción dice qué parte son); el resto vota en contra entre 0 y `en_contra_max`; `controlador` y `fondos` son la parte de cada uno y `sillas` las del directorio (con voto acumulativo, una silla se asegura con más de 1 de cada `sillas` + 1 votos). Después llega el acta (`diario.bolsa.junta.acta`). Ir en persona (parte 4b): mientras la junta no se hace, desde la ficha se puede elegir ir al salón del hotel (una sola junta al año; la primera vez llega quien preside el directorio de esa empresa, `StockQuote.ChairId`). Esa semana pasa el momento con `"fecha": "junta_accionistas"`, `"con": "presidencia_junta"` (quien preside la junta a la que fuiste; también escribe por Mensajito) y `"lugar": "lugar.junta_accionistas"` (el salón en 3D, `salida.junta_accionistas`). Sus opciones usan `jugador.junta_palabra('dividendo' | 'trabajadores')` (la pregunta queda en el acta, con el gerente general que responde) y `jugador.junta_saludar()`; las dos hacen que te conozcas con quien preside (sale en tu gente como "Preside el directorio de ..."). La credencial de la junta queda en tu carpeta (papel `junta`, pestaña Dinero). Llegar a gerente general (`"gerencia"` en `bolsa`, parte 4c): el cargo de gerente general de una carrera va en sus `cargos` con `"directorio": true` y `"desde"` (el cargo más alto desde el que el directorio elige): no está en la escalera, no se asciende ni sale en los avisos, y quien lo tuvo entra a otra empresa al cargo de `"desde"`. Cada año el gerente general se va con probabilidad `salida_anual` (o se jubila a los 65). Si el jugador trabaja en esa empresa en el cargo `"desde"` con `meses_minimos` y `desempeno_minimo`, o si quien preside el directorio le tiene `confianza_minima` (con probabilidad `por_conocidos`, y su opción vale `peso_conocidos`), se abre la búsqueda: llega una persona de afuera, se escribe `diario.bolsa.gerencia.llamado` y `semanas_entrevista` después pasa el momento con `"fecha": "entrevista_gerencia"`, `"con": "presidencia_junta"` y `"lugar": "lugar.sala_directorio"` (modelo `salida.sala_directorio`). Sus opciones usan `jugador.entrevista_gerencia('resultados' | 'plan' | 'franqueza' | 'retirarse')`. `semanas_decision` después el directorio decide (probabilidad `internos` por tu desempeño, tu respuesta y si te conoce) y escribe `diario.bolsa.gerencia.nombrado` (con el sueldo `sueldo`) o `diario.bolsa.gerencia.perdiste`. `jugador.es_gerente_general` dice si lo es hoy. En los `meses_resultados`, quien es gerente general o está en el cargo `"desde"` no puede comprar ni vender acciones de su empresa (periodo de bloqueo).
- Tu pega (Mercado 3d): un momento con `"fecha": "hecho_tu_empresa"` pasa la semana en que la empresa de la bolsa donde trabajas informa un hecho (no el dividendo ni el cambio de gerente); sus condiciones miran cuál con `jugador.hecho_tu_empresa` (el id del hecho, o `''`). También sirven `jugador.empresa_en_bolsa` (si tu empresa es de la bolsa), `jugador.acciones_tu_empresa` (cuántas acciones suyas tienes) y el efecto `jugador.vender_acciones_tu_empresa()`. Chile los usa para el rumor de recorte (con la semilla `semilla.chile.bolsa.recorte`, que despierta en el despido o en "te salvaste") y para el bono por resultados.
- Mercado mide meses y años, nunca días (regla del 05-12-2026): las fechas de "Lo que pasó" y los vencimientos se muestran con el mes, y el plazo de una orden en meses o semanas.
- `dividendo`: lo que reparte al año como parte del precio, en la `semana_dividendo` (después de las juntas de abril). Llega a la cuenta del banco con `movimiento.dividendo`, se anota `diario.bolsa.dividendo` y el precio baja en lo mismo.
- `parte_en_bolsa`: de quienes entran a una empresa grande en una carrera que una empresa de la bolsa contrata, qué parte llega a una de la bolsa.
- `empresa`: la clave del nombre de la empresa del mundo (la misma de los avisos y del banco). `carreras`: quién trabaja ahí; la primera es la de su gerente general.
- `impuesto_unico`: si la ganancia al vender paga el impuesto único de la bolsa. Se suma en el año (`AnnualIncome.StockGains`) y se cobra en la declaración anual con `impuesto_unico_bolsa` de `declaracion_anual`.
- Textos: cada `id` de instrumento, cada `empresa` y cada rubro tienen su texto.

Se compra y vende con `StockMarketRules.Buy` y `Sell` (a precio de mercado, desde la cuenta del banco). La app en el celular viene en la parte 2.

## Tu horario (actividades/)

Lo que el jugador puede pegar en su horario (rediseño R2, `docs/archivo/rediseno-vida.md`). El horario tiene 14 bloques: la tarde y la noche de cada día, de lunes a domingo. La mañana no se llena: la ponen el colegio, los estudios o el trabajo. Desde los 6 años, cada vez que cambia de etapa (por ejemplo, al entrar a estudiar) y, en el colegio, cada año el día que empiezan las clases (`inicio_ano_escolar` del país), el juego le sugiere un horario y detiene el tiempo para que lo arme. El sugerido mantiene casi todo lo del horario anterior que todavía se puede hacer (70 %) y elige lo demás según su forma de ser. Después la vida sigue sola con él.

Cada archivo es una lista:

```json
{ "id": "actividad.plaza_amigos", "edad_minima": 8, "edad_maxima": 17, "franjas": ["tarde"], "con": "amigo",
  "aporta": { "animo": 2, "salud": 1, "carino": 1 }, "tendencia": "jugador.extraversion" }
```

| Campo | Qué es |
|---|---|
| `id` | `actividad.<nombre>`; es también la clave de su nombre en `lang/` (corto, como en un sticker: "plaza con los amigos") |
| `edad_minima`, `edad_maxima` | Edades en que tiene sentido |
| `condiciones` | Condición extra en el lenguaje de condiciones (por ejemplo `jugador.tiene_celular`) |
| `franjas` | `tarde`, `noche` o las dos (por defecto, las dos) |
| `con` | Con quién se hace: `madre`, `padre`, `pareja`, `hijo`, `amigo`, `colega`, `rival`, `ex`, `companero` o `profe`. Solo se puede elegir si esa persona existe, y el cariño se mueve con ella |
| `aporta` | Cuánto mueve por cada bloque en que está, de -3 a 3: `animo`, `mente`, `salud`, `carino` (este último necesita `con`), `energia` (lo que cansa o descansa: dormir temprano descansa, el carrete cansa) y `apariencia` (hábitos que se notan: el deporte suma, el carrete resta) |
| `tiempo_libre` | `true` si es tiempo muerto (la tele, el celular): ese bloque cuenta como tarde libre para hacer algo con el tiempo parado, igual que uno vacío (ver "Hacer algo con el tiempo parado") |
| `tendencia` | Qué tan probable es que la elija alguien sin el jugador (simulador, horario sugerido); por defecto 50 |

Cómo pesa (`RoutineSystem`):

- **Ánimo:** cada semana se acerca un punto a `50 + 2 × (suma de animo)`, entre 15 y 85. Así el ánimo no se queda pegado en 0 ni en 100: los eventos lo sacuden y el horario lo devuelve a lo que tu vida da.
- **Mente:** cada mes se acerca un punto a `50 + 2 × (suma de mente)`, entre 15 y 90. Estudiar sirve, pero de a poco; dejarlo también se nota.
- **Salud:** cada mes sube o baja un punto si la suma de salud es 4 o más (o -4 o menos). El envejecimiento hace el resto.
- **Cariño:** cada mes, con cada persona de `con`, sube lo que diga `carino` en los dos sentidos (lo que tú sientes y lo que siente esa persona).
- Si una actividad deja de tener sentido (ya no hay amigos, pasó la edad), queda en el horario pero no cuenta hasta que la cambies.

## Preguntas para estudiar (preguntas/)

Estudiar de verdad (D5a en `docs/roadmap.md`): con el tiempo parado, en Estudios se elige un ramo y una tarde de estudio es un texto breve y 3 preguntas de alternativas del programa real del país. Cada archivo es **un ramo de un curso** (no una lista), en el paquete del país (`packs/countries/chile/preguntas/basica/matematica_5.json`):

```json
{ "ramo": "ramo.chile.matematica", "etapa": "etapa.chile.basica", "curso": 5,
  "fuente": "Bases Curriculares 2012 y Programa de Estudio de Matemática 5º básico (Mineduc)",
  "unidades": [
    { "id": "tema.chile.matematica.5.fracciones",
      "preguntas": [ { "id": "pregunta.chile.matematica.5.fracciones.1", "correcta": "b" } ] } ] }
```

| Campo | Qué es |
|---|---|
| `ramo`, `etapa`, `curso` | El ramo (de la etapa), la etapa y el curso. El ramo debe ser de ese curso y tener pruebas escritas |
| `fuente` | De dónde salen las preguntas (el programa oficial). Obligatoria: nada inventado |
| `unidades` | Los temas del año, en el orden del programa. Cada unidad tiene id `tema.*` y al menos 3 preguntas. Se estudia la unidad que va según las semanas de clases que llevan |
| `preguntas` | Id `pregunta.*`, `correcta` (la letra `a`, `b`, `c` o `d`) y `alternativas` (3 o 4; por defecto 3) |

Los textos van en `lang/` del país: `tema.x` es el título de la unidad, `tema.x.texto` el texto breve que se lee antes de responder, `pregunta.x` la pregunta, `pregunta.x.a`... las alternativas y `pregunta.x.por_que` lo que se muestra al fallar (la profe o la compañera lo explican). Las alternativas se muestran en otro orden cada vez.

El dominio de cada ramo (`StudyRules`) va de 0 a 100, por ramo y por año (en la carrera, por semestre; la nota de cada ramo al cerrar el semestre también sale del dominio). Al empezar el año parte de cómo rindes en clases (inteligencia, responsabilidad y tu rutina) y de lo que llevabas en ese ramo el año anterior; si va bajo lo que rindes en clases, cada semana de clases se acerca un poco a eso; sube con cada acierto (3 puntos bajo 50, 2 hasta 80, 1 desde ahí; 1 más si te lo explica la profe); no baja al fallar, y si pasan más de 3 semanas sin estudiarlo se olvida de a poco (1 punto cada 2 semanas, nunca bajo lo que rindes en clases). La nota de la prueba de un ramo con dominio sale del dominio más la inteligencia y la energía. Si faltas el día de la prueba (más probable con mala salud) hay recuperativa la semana siguiente.

Se puede estudiar sola, con una compañera del curso que te quiere (responde las mismas preguntas; acierta según su propia inteligencia y se suben el cariño los dos; una vez al mes cada una) o con el profe jefe (una vez al mes). Cada tarde gasta energía; si la mayoría de las respuestas fueron correctas, sube 1 la inteligencia; y si el ramo tiene la prueba anunciada, cuenta como preparación.

Hoy están todos los ramos con prueba escrita del colegio en Chile: en básica, Lenguaje y Comunicación (Lengua y Literatura en 7º y 8º), Matemática, Historia y Ciencias Naturales de 1º a 8º (40 por ramo y curso), Inglés de 5º a 8º (40) y Tecnología de 1º a 8º (20); en media, todos los ramos de formación general de 1º a 4º (40 en los principales; 20 en Tecnología, Filosofía, Educación Ciudadana y Ciencias para la Ciudadanía). Los archivos de media van en `preguntas/media/` y sus ids llevan `m` antes del curso (`tema.chile.matematica.m3.finanzas`, `pregunta.chile.matematica.m3.finanzas.1`) para no chocar con los de básica. Artes, Música y Educación Física no tienen prueba escrita, así que no llevan preguntas.

**Ramos de una carrera** (D5a2b): van en el paquete de la carrera (`packs/careers/software/preguntas/calculo_1.json`), con `"etapa"` igual al id de la carrera (`"carrera.software"`) y `"curso"` igual al semestre del plan (Cálculo I es el semestre 1, Cálculo II el 2). El ramo debe estar en la malla de la carrera en ese semestre (en cualquier institución: el mismo archivo sirve para la universidad, el instituto y el CFT que lo tengan) y no puede ser el ramo de título. Los ids llevan la carrera y el semestre (`tema.software.calculo.1.limites`, `pregunta.software.calculo.1.limites.1`) y los textos van en `lang/preguntas/` de la carrera. El semestre se reparte parejo entre las unidades (26 semanas). Cada semestre lleva 20 preguntas (4 unidades de 5). Las tres carreras tienen todos sus semestres. En la malla (`career.json`), un ramo con `"prueba_escrita": false` se evalúa con proyectos y no con pruebas (talleres, electivos, seminario de tesis): no lleva preguntas, y el contenido no carga si se le ponen.

**Ramos con proyecto** (D5a4): en la malla, un ramo con `"prueba_escrita": false` puede llevar `"entregas"` (de 1 a 4 por semestre; no en el ramo de título). Las entregas se reparten parejo en el semestre (con 3, en las semanas 6, 13 y 19 de 26). Cuando toca una, `jugador.entrega_pendiente` dice el ramo y `jugador.numero_entrega` cuál es, y el momento de la entrega (en el paquete de la carrera, `events/proyectos.json`) la hace con `jugador.entregar(esfuerzo)`: de -1 (a último minuto) a 2 (hacerlo todo tú). La calidad de cada entrega, de 0 a 100, sale de tu inteligencia, tu energía, el esfuerzo y lo responsable que es tu equipo (los 2 compañeros de la sección que más te quieren, `Education.ProjectRules`). La nota del ramo es el promedio de sus entregas llevado a la escala del país: 50 de calidad es la nota con que se aprueba. Una entrega que no alcanzó a ser momento cuenta como hecha con esfuerzo 0. Un ramo con `"elige_area": true` (el electivo de especialidad) se elige con `jugador.elegir_electivo('carrera.software.area.datos')`: queda la marca `electivo_<área>` y al postular en esa área te llaman más, con el `factor_electivo` del país (en Chile 1.25).

**Admisión a la universidad** (D5a5, la PAES de Chile): el país lleva `"admision"` con `minimo_postulacion` (458: el promedio de las pruebas obligatorias que pide la universidad), `promedio_colegio` (5,6: desde ahí el ranking sube sobre el NEM) y `pruebas`, cada una con su `id` y el `ramo` del colegio que mide (`{"id": "lectora", "ramo": "ramo.chile.lengua_literatura"}`; su nombre va en `admision.prueba.<id>`). `jugador.rendir_paes(preparación)` da la prueba: el NEM sale del promedio de los últimos cuatro años del colegio (4,0 = 100; 7,0 = 1.000), el ranking es el NEM y sube hacia 1.000 si tus notas pasan el promedio del colegio, y cada prueba sale de lo que dominas del ramo (tres cuartos) y tu inteligencia (un cuarto): 500 para quien sabe lo típico (55) y 13 puntos por cada punto sobre o bajo eso, más 40 por cada punto de preparación (0 a 3: el preu) y hasta 40 de suerte del día (`Education.AdmissionRules`). Si la das otra vez vale el mejor puntaje de cada prueba; el NEM y el ranking quedan. Un nivel de carrera con `"admision": {"corte": 700, "ponderacion": {"nem": 0.1, "ranking": 0.25, "lectora": 0.1, "matematica": 0.55}}` pide ese puntaje ponderado (los pesos suman 1); en sus condiciones se pregunta `jugador.alcanza('id del nivel')`, que además exige el mínimo del país. En los textos, `{puntajes}` se cambia por "NEM 612 · Ranking 680 · Lectora 540 · Matemática 590".

## Hacer algo con el tiempo parado (acciones/)

Lo que el jugador hace con el tiempo parado, desde cada grupo de la pantalla principal (D3 en `docs/roadmap.md`): estudiar para la prueba, juntarse con un amigo, hacer deporte, descansar. **Da resultado al tiro** (las barras cambian en verde o rojo) y **gasta tardes libres del mes**.

Las tardes libres salen del horario real (`FreeTimeRules`): cada bloque de la semana vacío o con una actividad `tiempo_libre` (la tele, el celular) es una tarde libre que se puede usar este mes, hasta 10. Si la semana está llena de deporte, amigos o hijos, quedan menos. Al empezar otro mes vuelven todas.

Cada archivo es una lista:

```json
{ "id": "accion.juntarse_amigo", "grupo": "gente", "con": "amigo", "edad_minima": 8,
  "cambia": { "felicidad": 3, "carino": 3, "energia": -1 } }
```

| Campo | Qué es |
|---|---|
| `id` | `accion.<nombre>`; es también la clave de su nombre en `lang/` ("Juntarte con {persona}"). `id.por_que` es la línea que explica por qué tiene sentido ahora y `id.resultado` lo que pasó; las tres pueden usar `{persona}` |
| `grupo` | Dónde aparece: `gente`, `estudios`, `trabajo`, `salud` o `dinero` |
| `edad_minima`, `edad_maxima` | Edades en que tiene sentido |
| `condiciones` | Condición extra (por ejemplo `jugador.prueba_anunciada`) |
| `con` | Con quién se hace (los mismos lugares que en `actividades/`): aparece una vez por cada persona que ocupa ese lugar. Además, `conocido` (alguien con quien tiene relación sin ser familia, pareja, amistad, rival ni ex: tu curso, tu pega, gente que conociste) `cualquiera` (cualquier persona viva de su vida, también la familia) e `interesante` (D4b2: la gente interesante de tu horario que todavía no conoces; si dice que sí, se conocen; si dice que no dos veces, se cierra la puerta); esas tres van siempre con `"solo_en_ficha": true` |
| `solo_en_ficha` | Si va solo en la ficha de cada persona (Tu gente) y no en la lista del grupo: con todos tus conocidos, la lista sería eterna |
| `condiciones_persona` | Condición sobre la persona, con `persona`: que trabaje en una pega del juego (`persona.trabaja`), que tenga de dónde prestarte (`persona.en_que_anda == 'jubilado'`) |
| `acepta` | Si la persona dice que sí, con `persona` (`persona.carino >= 50`). Si dice que no, la tarde se gasta igual, cambia lo de `si_no_acepta`, no pasa lo de `efectos` y se cuenta con `id.resultado.no` |
| `si_no_acepta` | Lo que cambia si dice que no (como `cambia`, sin `preparar_prueba`) |
| `efectos` | Lo demás que pasa si se hace y la persona dice que sí, en el lenguaje de los eventos: `persona.vincular('amistad')`, `plantar('semilla.te_prestaron_plata', persona)`, `jugador.dinero -= precio(6000)`. No se muestra antes: lo cuenta el resultado |
| `aporta` | Lo que la persona te puede aportar con esta acción, en una frase (una clave de `lang/`, `aporta.consejo_pega`). La ficha junta en "Lo que te puede aportar" las frases de las acciones que de verdad podrías hacer con esa persona ahora (D4b2); con la gente interesante que todavía no conoces, queda oculto hasta conversar |
| `tardes` | Cuántas tardes libres gasta, de 1 a 3 (por defecto 1) |
| `icono` | El dibujo de la acción en Tu gente (D16c): `charla` (por defecto), `salida`, `cine`, `comida`, `cafe`, `arbol`, `sol`, `pelota`, `pesas`, `libro`, `regalo`, `corazon`, `risa`, `secreto`, `manos`, `plata`, `pega`, `casa`, `viaje`, `baile`, `copa` o `adios`. Cada nombre es un dibujo `accion.<nombre>` en `Icons.cs` de Unity; un nombre que no está en la lista no carga |
| `tiempo_libre` | Si sale en la ventanita de **Tiempo libre** de la barra (D16c-B2): `{ "grupo": "salir", "icono": "🎬" }`. Grupos: `salir`, `deporte`, `aprender` y `casa`. El emoji necesita su PNG en `Resources/Iconos` de Unity (una prueba lo exige) y la acción, su nombre corto en `id.corto` ("Cine"). Si lleva `con`, también necesita `lugar`: ahí se elige con quién |
| `veces_al_mes` | Cuántas veces se puede hacer al mes, con cada persona si lleva `con` (por defecto 1) |
| `cambia` | Lo que cambia al hacerla, de -8 a 8: `felicidad`, `salud`, `inteligencia`, `apariencia`, `energia`, `carino` (lo que se sienten los dos con la persona; necesita `con`) y `preparar_prueba` (un nivel más de preparación para la prueba anunciada; necesita la condición `jugador.prueba_anunciada`). Es también lo que el jugador ve antes de elegirla |
| `lugar` | El lugar del mapa de tu barrio donde se hace (`lugar.barrio.mall`, ver más abajo). Con lugar, la acción no va en la lista del grupo ni en la ficha: se elige tocando el lugar, y ahí se elige con quién (con `con: cualquiera` o `conocido` no hace falta `solo_en_ficha`, y no lo lleva) |
| `solo` | Con `con`: si también se puede ir sin nadie (ver una película, entrenar). Sin persona no cambia el cariño, y lo que pasó se cuenta con `id.resultado.solo` |
| `precio` | Lo que cuesta tu parte, por país (`{ "pais.chile": 6000, "pais.argentina": 8000 }`), en dinero de los paquetes: se lleva a precios de hoy como `precio()`. Tiene que estar en todos los países (o en el suyo, si la acción es del paquete de un país). Lo pagas desde los 18; antes "lo paga tu casa". Se cobra solo si fueron (si te dijo que no, no hubo cine), y si no te alcanza la plata no se puede |
| `le_gusta` | Condición sobre la persona (`persona.apertura >= 60`): a quien la cumple le gusta especialmente, y sale como motivo al sugerir con quién ir (`id.le_gusta`, "Le encanta el cine") |

**El mapa de tu barrio (barrio/, D5c2, Isaias aprobó "cada sección es un lugar que se toca" el 22-11-2026).** Tu gente abre un mapa chico de tu barrio. Cada archivo de `barrio/` es una lista de lugares, en el orden en que salen:

```json
{ "id": "lugar.barrio.mall", "forma": "mall" }
{ "id": "lugar.chile.fonda", "forma": "fonda", "condiciones": "mundo.mes == 9" }
```

| Campo | Qué es |
|---|---|
| `id` | `lugar.barrio.<nombre>` en base y `lugar.<país>.<nombre>` en un país; es la clave de su nombre en `lang/` e `id.descripcion` la de una línea que lo cuenta |
| `forma` | Su forma 3D en el mapa (Unity la dibuja: `plaza`, `mall`, `fonda`...) |
| `edad_minima`, `edad_maxima`, `condiciones` | Cuándo está: el bar desde los 18, la fonda solo en septiembre |
| `abre` | En vez de sus acciones, abre `casa` (vuelves a tu casa), `estudios` (tu sala, si vas a clases), `trabajo` (tu oficina, si tienes equipo) o `salud` (D8-1b: el lugar de salud con el mismo id, con sus médicos y pedir hora) |
| `acciones` | Acciones que ya existen y también se hacen ahí (en la casa de tus amigos, `accion.juntarse_amigo`) |
| `momentos` | Los `"lugar"` de los momentos que pasan ahí (D5c3): tu colegio tiene `lugar.sala`, `lugar.patio`...; la plaza, `lugar.plaza`. Cuando un momento detiene el tiempo, la escena va a ese lugar con la persona del momento destacada: tu casa, tu sala o tu pega con su gente, o el lugar del barrio de cerca. El id del propio lugar también cuenta. Un lugar de momento va en un solo lugar del barrio |

Los lugares de base salen en todos los países; **los del paquete de un país solo en ese país**, y el mapa dice "Solo en Chile" (regla de Isaias: se compra el país porque trae cosas que ningún otro tiene). Chile trae la fonda del barrio en septiembre (bailar cueca, comer empanadas en la ramada); Argentina, la cancha de fútbol 5 (jugar un picado, la cancha se paga entre todos). Las acciones del paquete de un país también son solo de ese país.

Al elegir **con quién**: salen 3 sugeridos grandes, cada uno con un motivo real (le gusta lo que van a hacer según su forma de ser, o hace cuánto que no salen: cada relación recuerda la última vez que hicieron algo juntos, y también cuentan los momentos vividos con esa persona), y "Elegir a otra persona" con pestañas (pareja, familia, amigos, curso, pega, conocidos), primero los más cercanos.

Con un momento esperando, primero se decide el momento: mientras tanto no se puede hacer nada.

**Todo momento nuevo dice dónde pasa** (`"lugar"` del evento) y ese lugar tiene que estar en los `momentos` de algún lugar del barrio, para que la escena lo muestre (la prueba `TodoLugarDeMomento_TieneSuLugarEnElBarrio_OEstaEnLaListaSinEscena` lo revisa). Solo tu banco (`lugar.dinero`), el casino, el local de la PAES y tu negocio no tienen escena todavía.

La pareja por etapas (D4d1, en `packs/base/acciones/pareja.json` y `packs/base/events/pareja.json`): en la ficha de alguien que te puede gustar está "Invitar a una cita" (dice que sí si le gustas y te quiere 50 o más: empiezan a salir); con tu pareja, "Pedirle pololeo" (después de 4 semanas saliendo), "Proponerle vivir juntos" (adultos, con 6 meses de pololeo y una casa tuya) y "Terminar" (si están casados, la separación sigue por el juzgado). La otra persona también toma la iniciativa: te invita a salir (`evento.pareja.te_invita`), te pide pololeo, propone vivir juntos o arrendar juntos; si salir no resulta, se deja de escribir (`evento.pareja.no_resulto`). La gente nueva se conoce en los lugares reales de tu horario (`con: alguien_nuevo`: el carrete, la cancha, la casa de tus amigos, la pega, el campus). Los hijos piden vivir juntos o un pololeo largo (conversar de hijos desde los 2 años de pololeo); un compañero de casa, solo no vivir con la pareja. Si muere tu pareja quedas en viudez: el duelo, el primer año y, por 6 meses, nada de citas; en Tu gente sigue como "Fue tu pareja".

La vida de pareja (D4d2, en `packs/base/events/pareja_vida.json`; Isaias eligió que la infidelidad sea **insinuada y solo entre adultos**): con alguien real con química (`persona.hay_quimica`) puede llegar la tentación; si cedes, queda `semilla.infidelidad` con esa persona de testigo, y meses o años después le cuenta todo a tu pareja (`evento.pareja.infidelidad_se_sabe`: decir la verdad o negarlo; el rencor que deja puede hacer que tu pareja se vaya). Tu pareja también puede engañarte, con alguien con nombre de su vida (`con: alguien_nuevo_de_tu_pareja`), sobre todo si la relación está mal: perdonas o terminas, y esa persona queda como rival. Los celos nacen de lo que pasa de verdad: una amistad con química, tu ex que te escribe. Desde la ficha de tu pareja hay una escapada de fin de semana y un viaje de una semana, con su costo real, sus tardes y la foto en la casa.

La gente interesante de tu horario (D4b2, en `packs/base/acciones/gente_interesante.json`; reglas en `Life/InterestingPeopleRules.cs`): en Tu gente, arriba, "Gente que podrías conocer" muestra hasta 3 personas reales con algo que darte, solo donde de verdad las verías. En tu pega, después de 2 meses, alguien con un cargo más alto que el tuyo en tu misma empresa (solo cargos que existen en una empresa de ese tamaño; como mucho 2 por pega). En la universidad, alguien que hace clases en tu carrera y trabaja en ella (solo carreras enteras del juego). Para conocerla hay que acercarse (`accion.acercarte`, `con: interesante`): te pesca según lo que te tiene y, si trabajas, según tu desempeño; si no te pesca 2 veces, se cierra la puerta. Desde ahí es un conocido más y su ficha dice lo que te puede aportar (`aporta`): un consejo de lo tuyo (`accion.consejo_pega` sube tu desempeño; `accion.consejo_estudios`, tu inteligencia), una recomendación para un ascenso si manda en tu área (`accion.recomendacion_ascenso` deja `semilla.recomendacion_ascenso` y, semanas después, `evento.ascenso_recomendado` te ofrece subir de cargo), recomendarte en su pega si buscas trabajo o prestarte plata. Si dejas esa pega o esa carrera, ya no la ves. Al conocer a la primera, aparecen tarjetas de presentación en la mesa de la casa (`escena.casa.tarjetas_presentacion`).

Las acciones con cada persona (D4c, en `packs/base/acciones/gente.json`): conversar con un conocido (el cariño sube de a poco), invitarlo a salir (si te quiere 50 o más dice que sí y nace la amistad: así nace una amistad por tu iniciativa, además de las invitaciones de D4b), pedirle plata prestada a quien trabaja o está jubilado (queda la semilla de devolverla: `evento.devolver_plata`), pedirle a quien trabaja en una pega del juego que te recomiende (tu búsqueda pasa a ser por contacto, con esa persona) y hacer las paces con un rival (deja de serlo si el rencor no es muy grande) o con un ex.

Más cosas para hacer con quien quieras (D16c, en `packs/base/acciones/persona.json`; pedido de Isaias del 27-12-2026): conversar, regalarle algo, contarle un secreto (si confía en ti 35 o más), hacerle una broma (según su amabilidad, el cariño y si te guarda rencor) y pedirle perdón (si te guarda rencor 20 o más; no perdona sobre 70). El precio del regalo ($8.000 en Chile, $15.000 en Argentina) y los cortes son estimaciones de diseño, sin fuente. La pantalla sale de `LifePresenter.PeopleHome()` y la ventanita de cada persona, de `LifePresenter.PersonSheet(id)`.

Cosas para hacer en tu pega (D16c, parte 3, en `packs/base/acciones/pega.json`; grupo `trabajo`, pedido de Isaias del 27-12-2026): hacer un curso, ponerte al día, preguntarle a tu jefa cómo vas y almorzar con el equipo. Salen en la ventanita de tu empresa (`LifePresenter.WorkCompany()`), junto con lo que puedes pedir. El precio del almuerzo ($8.000 en Chile, $15.000 en Argentina) y lo que suma cada cosa son estimaciones de diseño, sin fuente. Lo que se puede pedir pero todavía no (un momento `a_pedido` con `"lugar": "lugar.trabajo"`) se ve con candado si su texto tiene la clave `<texto>.falta`, donde `{0}` es cuánto llevas en la pega ("Desde los 6 meses en la pega. Llevas 4 meses."). La tarea del mes se puede hacer sin esperar su plazo (`LifeSession.StartWorkTask()`): abre el mismo momento, con las mismas reglas.

## Lo que quiero (deseos/)

Rediseño R2c. En cada etapa del horario (cada año escolar, la universidad, un trabajo) el personaje quiere hasta 3 cosas que **nacen de su vida**: se eligen entre los deseos cuyas condiciones se cumplen y que todavía no tiene. El jugador marca con destacador los que persigue: el horario sugerido pone más seguido su `actividad`. Cada mes se revisa si se cumplió (ánimo +3, o +6 si lo perseguía, y su línea en el diario). Al cambiar de etapa, lo que perseguía y no pasó queda "perdido" (ánimo -3 y su línea en el diario); lo demás se le pasa sin pena. Lo mismo no se quiere dos etapas seguidas.

```json
{ "id": "deseo.amigo_de_verdad", "edad_minima": 6, "edad_maxima": 17,
  "condiciones": "jugador.amigos == 0", "cumplido": "jugador.amigos >= 1",
  "actividad": "actividad.plaza_amigos", "peso": 30 }
```

| Campo | Qué es |
|---|---|
| `id` | `deseo.<nombre>`; es la clave de su frase en `lang/` ("Tener un amigo de verdad"). También deben existir `<id>.cumplido` y `<id>.perdido`, las líneas del diario |
| `edad_minima`, `edad_maxima` | Edades en que tiene sentido |
| `condiciones` | De qué vida nace (si falta, de cualquiera) |
| `cumplido` | Cuándo se cumple (obligatorio). Si ya se cumple, el deseo no nace |
| `con` | Con quién es (como en los eventos): en las condiciones es `persona` y en la frase `{persona}` |
| `actividad` | La actividad del horario que ayuda: si lo persigue, se sugiere más |
| `peso` | Qué tan probable es frente a otros deseos (10) |
| `repetible` | Si se puede volver a querer en otra etapa después de cumplirlo (false) |

## Juzgados (courts/) y vida civil

Una **causa judicial** es un proceso que dura meses: tiene un RIT (por ejemplo `C-1532-81`), un tribunal y etapas con sus plazos, como la carpeta de cartulina del juzgado. Una causa **nunca empieza sola**: la abre un evento con `abrir_causa('causa.x')` por algo que hizo el jugador (dejó de pagar una deuda, se casó y se separó). Los tipos de causa van en `courts/*.json` del paquete de **un país** (cada país tiene sus tribunales y plazos):

```json
[
  { "id": "causa.chile.cobro_deuda", "tribunal": "tribunal.chile.civil", "prefijo_rit": "C",
    "etapas": [
      { "id": "demanda", "semanas": 6 },
      { "id": "requerimiento", "semanas": 1, "espera": true },
      { "id": "remate", "semanas": 12 }
    ],
    "resultados": ["avenimiento", "pago", "terminada"] }
]
```

| Campo | Qué es |
|---|---|
| `id` | Id estable: `causa.<país>.<nombre>`. Es también la clave de su nombre en lang/ |
| `tribunal` | Clave del nombre del tribunal: `tribunal.<país>.<nombre>` |
| `prefijo_rit` | Letra con que empieza su RIT o rol (`C` en lo civil y familia) |
| `etapas` | En orden; la causa empieza en la primera. `semanas` es su plazo. Si `espera` es false, al cumplirse el plazo pasa sola a la siguiente (o, si es la última, la causa termina como `terminada`). Si es true, se queda ahí hasta que un evento la mueva. El nombre de cada etapa es `<id de la causa>.etapa.<id de la etapa>` |
| `resultados` | Cómo puede terminar. Su texto es `<id de la causa>.resultado.<resultado>`. Si la última etapa no espera, debe estar `terminada` |
| `termina_si_muere_la_otra_parte` | Si la causa se cierra sola cuando muere la otra parte (un divorcio), como `fallecimiento` (que debe estar en `resultados`; su texto queda en el diario) |

**Un evento que sigue a la causa:** `"condiciones": "causa_en('causa.chile.divorcio', 'audiencia_preparatoria')"` con `"probabilidad_anual": 1` pasa la primera semana en que la causa está en esa etapa y ya se cumplió su plazo. Sus opciones mueven la causa (`causa('causa.x').avanzar()`, `.ir_a('sentencia')`) o la cierran (`.cerrar('divorcio')`).

**Vida civil:** `uniones_civiles` en country.json lista las uniones que reconoce la ley del país (en Chile, `union.chile.matrimonio` y `union.chile.auc`). `jugador.unirse('union.x')` une al jugador con su pareja, en ambos sentidos. Si después se separan (`jugador.terminar_pareja()`), **siguen unidos ante la ley** (`jugador.separado` es true) hasta que algo la termine con `jugador.terminar_union()`: la sentencia de divorcio, el aviso en el Registro Civil. Si muere el cónyuge, la unión deja de existir (`jugador.viudo`).

**Marcas de la pareja:** toda marca que empieza con `pareja.` es de la pareja de hoy y se borra sola cuando la pareja termina.

**Momentos por pasos (`sigue`, JD2a):** una opción puede llevar `"sigue": ["evento.a", "evento.b"]`. Al elegirla, después de sus efectos se abre al tiro el primero de la lista que cumpla sus `condiciones`. Un momento que está en el `sigue` de otro nunca llega solo, y no puede tener `probabilidad_anual`, `fecha`, `semilla` ni `carta`. Ejemplo: la pedida de matrimonio (`packs/base/events/pedida.json`): dónde, el anillo, cómo y la respuesta.

**Hijos después de separarse (cuidado personal):** mientras sus papás son pareja, los hijos viven con los dos. Si se separan, cada hijo menor queda **por acordar** (`jugador.hijos_por_acordar`) hasta que un evento decida: `jugador.quedarse_con_hijos()` (viven con el jugador), `jugador.hijos_con_el_otro()` (con su otro papá o mamá) o `jugador.cuidado_compartido()` (con los dos). `jugador.coprogenitor` es la otra parte (el otro papá vivo del hijo menor más chico de papás separados; si ya no hay papás separados, el otro papá de su hijo menor más chico, para que una decisión pendiente no quede sin persona). La compra del supermercado, la casa de la escena y los gastos por `jugador.hijos_en_casa` solo cuentan a los hijos que viven con el jugador. Si muere el papá con quien vivía un hijo, vuelve a vivir con el otro.

**Montos que se reajustan:** `causa('causa.x').monto` se escribe y se lee en dinero de hoy, pero se guarda en dinero de los paquetes: si suben los precios, el monto sube con ellos (como una pensión de alimentos reajustada por el IPC). Un gasto mensual que lo cobra usa `"a_precios_de_hoy": true`.

## El lenguaje de condiciones y efectos

**Condiciones** (deben dar verdadero o falso): `jugador.edad >= 17 && !jugador.tiene('rindio_paes')`

- Comparar: `==  !=  <  <=  >  >=`
- Combinar: `&&` (y), `||` (o), `!` (no), paréntesis
- Calcular: `+  -  *  /`
- Textos entre comillas: `'chile'`; sí/no: `true`/`false` (o `verdadero`/`falso`); vacío: `nada`

**Efectos** (cambian el mundo): `jugador.salud -= 10`, `jugador.felicidad += 5`, `jugador.salud = 50`, `plantar('semilla.x')`, `semilla('semilla.x').cerrar`.

### Lo que existe

| Escribes | Qué es |
|---|---|
| `jugador.edad`, `jugador.edad_semanas` | Edad en años o semanas |
| `jugador.salud`, `jugador.felicidad`, `jugador.inteligencia` | 0 a 100, se pueden cambiar |
| `jugador.energia`, `jugador.apariencia` | 0 a 100, se pueden cambiar. La energía se acerca cada semana a la que deja su vida (horario, pega, estudios, hijos chicos, salud) y la apariencia parte de lo heredado y se mueve un punto al mes con sus hábitos, su salud y su edad (`Life.EnergyRules`, `Life.LooksRules`). Unas vacaciones, por ejemplo, hacen `jugador.energia += 25` |
| `jugador.vivo`, `jugador.sexo` | `true`/`false`; `'femenino'`/`'masculino'` |
| `jugador.genero` | Género con que vive y figura en su registro: `'femenino'`, `'masculino'` o `'no_binario'`. Al nacer, el de su sexo |
| `jugador.identidad` | Género que siente (oculto). Si es distinto de `jugador.genero`, puede vivir ese camino con los eventos |
| `jugador.orientacion` | `'heterosexual'`, `'homosexual'`, `'bisexual'` o `'asexual'` (oculta) |
| `jugador.apertura`, `.responsabilidad`, `.extraversion`, `.amabilidad`, `.neuroticismo` | Personalidad oculta, 0 a 100 (solo lectura) |
| `jugador.pais`, `jugador.ciudad`, `jugador.comuna` | Ids del lugar donde vive, por ejemplo `'comuna.puente_alto'` |
| `jugador.nivel_hogar` | Nivel socioeconómico del hogar, 0 a 100 |
| `jugador.etapa` | Etapa educativa actual, por ejemplo `'etapa.chile.basica'`, o `''` |
| `jugador.en_clases` | Si va a un curso y esa semana hay clases (no son vacaciones de verano ni de invierno) |
| `jugador.curso` | En qué año de su etapa va (1 a 8 en básica, 1 a 4 en media), o 0 si no va a un curso |
| `jugador.companeros` | Cuántos compañeros con nombre tiene en su curso |
| `jugador.prueba_anunciada` | Si hay una prueba anunciada para la semana que viene (la que se juega como momento). Con ella se puede usar `jugador.preparar_prueba(n)`, de 0 a 3: cada punto sube la nota unas 0,3 |
| `jugador.prueba_devuelta` | Si esta semana le devolvieron la prueba anunciada con su nota |
| `jugador.nota_prueba` | La nota de esa prueba, en la escala de 1 a 7 (en Argentina se lleva a esa escala), o 0 |
| `jugador.prueba_aprobada` | Si esa prueba quedó aprobada |
| `jugador.promedio` | Su promedio general del año que va (en vacaciones, el del año pasado), en la escala de 1 a 7, o 0 |
| `jugador.rojos` | En cuántos ramos va con promedio rojo este año |
| `jugador.repitio` | Cuántos años repitió |
| `jugador.semestres_cursados` | Semestres que cursó en la carrera que estudia, aprobados o no (la gratuidad mira estos) |
| `jugador.en_la_u` | Si estudia en la universidad, el CFT o el instituto y ya tiene sección (sus compañeros con nombre) |
| `jugador.en_la_pega` | Si trabaja (con contrato o informal) y ya tiene su equipo: jefe o jefa y colegas con nombre |
| `jugador.estudiar_semestre(n)` | Suma `n` (de -3 a 3 en total) a cuánto se prepara este semestre: estudiar en grupo suma, la fiesta antes del examen resta. Cada punto mueve la nota de los ramos unas 0,3. Se vuelve a 0 al cerrar el semestre (solo efectos, mientras estudia) |
| `jugador.madre`, `jugador.padre` | Otro personaje con los mismos datos (`jugador.madre.edad`), o `nada` si no hay |
| `jugador.pareja` | Su pareja actual (otro personaje: `jugador.pareja.edad`), o `nada`. Usa `jugador.pareja != nada && ...` antes de leer sus datos |
| `jugador.hijos` | Cuántos hijos vivos tiene (biológicos o adoptados) |
| `jugador.adoptado` | `true` si llegó a su familia por adopción |
| `jugador.formar_pareja()` | Crea una pareja de edad parecida (±4 años, mínimo 18), del mismo lugar, con nombre del país, del género que le atrae según su orientación (solo efectos). `jugador.formar_pareja('femenino')` la pide de un género. Para hijos biológicos, revisa `jugador.sexo != jugador.pareja.sexo` |
| `jugador.adoptar()` | Llega por adopción un niño o niña de 0 a 5 años; su pareja (si tiene) también es su madre o padre. Lleva el primer apellido de quien adopta y luego el de su pareja. Escribe `diario.adopcion_hija` o `diario.adopcion_hijo` (solo efectos) |
| `jugador.cambiar_genero('género')` | Cambia el género registral (`'femenino'`, `'masculino'` o `'no_binario'`). El sexo al nacer no cambia (solo efectos) |
| `jugador.cambiar_nombre()` | Le da un nombre de pila nuevo del país, acorde a su género (solo efectos) |
| `jugador.terminar_pareja()` | Termina la pareja; la otra persona sigue en el mundo (solo efectos) |
| `jugador.tener_hijo()` | Nace un hijo del jugador y su pareja (si tiene): apellido del padre y luego el de la madre, personalidad mitad heredada y mitad propia. Escribe `diario.nace_hija` o `diario.nace_hijo` (solo efectos) |
| `jugador.estudia` | Id de la carrera que estudia (`'carrera.software'`), o `nada` |
| `jugador.nivel_estudio`, `jugador.institucion` | Nivel que estudia y dónde (`'cft'`, `'instituto'`, `'universidad'`), o `nada` |
| `jugador.semestres_aprobados` | Semestres aprobados; se puede cambiar mientras estudia (reprobar resta uno) |
| `jugador.semestres_carrera` | Duración formal del nivel que estudia |
| `jugador.titulado` | Si tiene algún título |
| `jugador.titulado_en('carrera.x')` | Si se tituló de esa carrera (o de ese nivel exacto) |
| `jugador.titularse()`, `jugador.desertar()` | Termina los estudios con título, o sin él (solo efectos) |
| `si(condición, a, b)` | Vale `a` si se cumple la condición y `b` si no. Útil en tendencias: `si(jugador.tiene('liceo_tp'), 30, 10)` |
| `estudiar('nivel')` | Empieza a estudiar ese nivel de carrera (solo efectos) |
| `jugador.tiene('x')` | Si tiene la marca `x` |
| `jugador.marcar('x')`, `jugador.desmarcar('x')` | Pone o quita una marca (solo efectos) |
| `mundo.anio`, `mundo.mes`, `mundo.semana`, `mundo.semanas_totales` | Fecha del juego (mes de 1 a 12) |
| `jugador.dinero` | Su saldo, en la moneda del país donde vive. Se puede cambiar (`jugador.dinero += precio(20000)`) y puede quedar negativo |
| `precio(monto)` | Lleva un monto escrito en dinero de los paquetes a precios de hoy, en el país del jugador: `precio(15000)` |
| `mundo.inflacion` | Cuánto subieron los precios en los últimos 12 meses en el país del jugador, en porcentaje (`3.4` es 3,4 %) |
| `mundo.regimen_inflacion` | Régimen de inflación actual del país del jugador, por ejemplo `'economia.inflacion.alta'` |
| `mundo.ciclo`, `cambiar_ciclo('id')` | Fase del ciclo económico del país del jugador (`'economia.ciclo.crisis'`), y provocar otra (solo efectos) |
| `mundo.indice_precios` | Cuántas veces más cuesta todo que al empezar el mundo (1 al principio) |
| `jugador.trabajar(sueldo)`, `jugador.trabajar(sueldo, 'honorarios')`, `jugador.trabajar(sueldo, 'informal')` | Empieza un trabajo con ese sueldo bruto mensual, en dinero de los paquetes; sin tipo es `'dependiente'` (con contrato). `'informal'` es sin contrato: recibe todo el sueldo, pero no cotiza ni paga impuesto, y esos meses no suman a su pensión (lagunas). Reemplaza el trabajo anterior (solo efectos). Ejemplo: `jugador.trabajar(sueldo_titulo() * 1.1)` |
| `jugador.hijos_menores` | Cuántos hijos vivos menores de 18 tiene |
| `jugador.hijos_en_casa`, `jugador.hijos_con_otro` | Hijos menores que viven con el jugador (también los de cuidado compartido) o con su otro papá o mamá |
| `jugador.hijos_en_casa_entre(desde, hasta)` | Cuántos hijos menores que viven con el jugador tienen entre esas edades (años cumplidos, las dos incluidas) |
| `jugador.hijos_a_cargo`, `jugador.hijos_por_acordar` | Hijos menores de papás separados que viven solo con el jugador, o a los que aún no se les decide con quién viven |
| `jugador.coprogenitor` | El otro papá o mamá de sus hijos menores: de preferencia el de una pareja anterior (vivo); si no hay, el de su hijo menor más chico (o de su hijo más chico). `nada` si no tiene hijos con otra persona |
| `jugador.quedarse_con_hijos()`, `jugador.hijos_con_el_otro()`, `jugador.cuidado_compartido()` | Deciden con quién viven los hijos menores de papás separados (solo efectos) |
| `jugador.gastos`, `jugador.meses_en_rojo` | Lo que pagó en gastos el último mes, y cuántos meses seguidos terminó con el dinero en negativo |
| `arriendo('vivienda.pieza')` | Arriendo típico de un contrato nuevo de ese tipo en la comuna donde vive, en dinero de los paquetes (para comparar: `jugador.sueldo_liquido > precio(arriendo('vivienda.departamento')) * 2.5`) |
| `compra('compra.basica')` | Lo que le tocaría pagar al mes por esa compra, para los de su casa y a medias si tiene pareja, en dinero de los paquetes (para comparar: `jugador.sueldo_liquido > precio(compra('compra.con_antojos')) * 5`) |
| `jugador.elegir_compra('compra')` | Desde ahora hace esa compra de comida cada mes (solo efectos) |
| `tarifa('servicio.celular.plan')` | Lo que cuesta al mes esa opción de un servicio, en dinero de los paquetes |
| `jugador.contratar('opción')`, `jugador.cancelar_servicio('servicio')` | Contrata esa opción (cambia la que tenía del mismo servicio) o deja de pagar el servicio (solo efectos) |
| `jugador.servicio('servicio.celular')` | La opción que tiene contratada de ese servicio, o `nada` |
| `jugador.compra` | La compra de comida que eligió, o `nada` si todavía no decide |
| `jugador.prevision`, `jugador.prevision_privada` | Su previsión de salud (`'prevision.chile.fonasa'` o el id del plan privado), o `nada` si su país no tiene `economia.salud`; y si tiene un plan privado |
| `jugador.tramo_salud` | El tramo de la previsión pública que le toca por lo que gana (`'prevision.chile.fonasa.tramo_b'`), aunque tenga un plan privado |
| `jugador.precio_plan_salud` | Lo que cuesta al mes su plan privado a su edad, a precios de hoy (0 en la pública) |
| `plan_salud('prevision.x')` | Lo que costaría al mes ese plan a su edad, en dinero de los paquetes (para comparar: `jugador.sueldo * 0.07 >= precio(plan_salud('prevision.chile.isapre.preferente'))`) |
| `jugador.afiliarse('prevision.x')` | Se cambia a ese plan privado o vuelve a la pública con su id (solo efectos) |
| `copago('atencion.x')`, `jugador.puede_atenderse('atencion.x')` | Lo que pagaría por esa atención con su previsión (dinero de los paquetes), y si su previsión le deja atenderse ahí |
| `jugador.atenderse('atencion.x')` | Se atiende: paga el copago (queda en la cartola del mes) y se anota la fecha. Es un error si no puede atenderse ahí (solo efectos) |
| `jugador.anotar_ficha('diagnostico.x')`, `jugador.anotar_ficha('diagnostico.x', 'sin_tratamiento')` | Anota un diagnóstico en la ficha médica, con la fecha de hoy y la persona del evento como el médico que lo dijo (solo efectos, D8-1) |
| `jugador.retirar_remedio('diagnostico.x')` | En la opción del consultorio: si su farmacia tiene el remedio de esa receta (`en_cesfam`), se lo da gratis; si no, la receta queda para comprarla en la farmacia (solo efectos, D8-E1c) |
| `jugador.veces_este_mes('accion.x')` | Cuántas veces hizo esa acción este mes, con quien sea |
| `jugador.dar_licencia('diagnostico.x', días)` | El médico le da una licencia por esa causa (solo efectos, D8-2a; ver "Licencias médicas"). Sin trabajo, o en un país sin licencias, no pasa nada |
| `jugador.dar_licencia_mutual('diagnostico.x', días)` | Licencia por un accidente del trabajo o de trayecto (D8-2c): la da y la paga la mutual (Ley 16.744), queda autorizada al tiro, sin meses cotizados y pagada desde el primer día. Con trabajo informal, sin subsidio |
| `jugador.reclamar_licencia(0 o 1)`, `jugador.no_reclamar_licencia()` | Reclama el rechazo de su licencia (1: con informe de su médico, gasta 2 tardes; 0: 1 tarde) o lo acepta (solo efectos, D8-2a) |
| `jugador.pedir_invalidez()`, `jugador.no_pedir_invalidez()`, `jugador.otra_opinion_invalidez()` | Lo que decide cuando su médico le propone la pensión de invalidez: la pide en su AFP, vuelve a la pega con su secuela, o pide otra opinión (1 tarde, una sola vez; vuelve a decidir en 2 semanas) (solo efectos, D8-3a) |
| `jugador.declarar_invalidez('verdad' o 'fuerte' o 'exagera')` | Lo que cuenta delante de la comisión médica: cambia la probabilidad del dictamen (solo efectos, D8-3a) |
| `jugador.reclamar_invalidez(0 o 1)`, `jugador.no_reclamar_invalidez()` | Reclama el dictamen rechazado (1: con un examen nuevo, 2 tardes y su precio; 0: 1 tarde) o lo acepta (solo efectos, D8-3a) |
| `jugador.media_jornada_invalidez()`, `jugador.dejar_pega_invalidez()`, `jugador.seguir_pega_invalidez()` | Con la invalidez aprobada: sigue con media jornada (la mitad del sueldo), deja la pega o sigue igual (solo efectos, D8-3a) |
| `jugador.aceptar_credito_casa()`, `jugador.ver_respuesta_banco()` | Sigue con el crédito hipotecario del banco de menor tasa que se lo preaprobó, o solo lee la respuesta (solo efectos, D7b-1c) |
| `jugador.elegir_casa()`, `jugador.ofrecer_casa()`, `jugador.pensar_casa()`, `jugador.seguir_buscando_casa()` | Lo que decide en la visita a una casa en venta: se la queda, ofrece menos (el dueño contesta en días), lo piensa (decide después en la app) o la deja (solo efectos, D7b-1b; es un error si no está viendo ninguna casa) |
| `jugador.terminar_cita_flechazo()` | Se conocieron en persona en la cita de Flechazo de esta semana: anota `diario.flechazo.primera_cita` (solo efectos; es un error sin cita) |
| `jugador.cita_flechazo`, `jugador.lugar_cita_flechazo` | Si tiene una cita de Flechazo esta semana, y en qué lugar (`lugar.barrio.cafe`, `bar` o `parque`; nada si no tiene) |
| `jugador.atender_hora()` | Se atiende en su hora médica: paga lo que cobra ese médico con su previsión y la consulta queda anotada (solo efectos, D8-1b; es un error sin hora) |
| `jugador.riesgo('riesgo.x')` | `'alto'` o `'bajo'` según su ficha, o `nada` si a su edad todavía no se mira |
| `jugador.riesgo_enfermedad('diagnostico.x')` | Por cuánto multiplican hoy su riesgo de esa enfermedad las causas que tiene (el producto de sus `por`; 1 si no tiene ninguna) |
| `jugador.semanas_desde_diagnostico('diagnostico.x')` | Semanas desde la última vez que un médico le dijo eso (9999 si nunca) |
| `jugador.semanas_desde_atencion` | Semanas desde su última atención (9999 si nunca) |
| `jugador.arrendar('tipo')` | Firma un contrato de ese tipo de vivienda en su comuna: deja la garantía (y recupera la del contrato anterior, si tenía) y vive por su cuenta (solo efectos) |
| `jugador.renovar_arriendo()`, `jugador.dejar_arriendo()` | Renueva el contrato por otro plazo, o lo deja: recupera la garantía y vuelve a vivir con su familia (solo efectos) |
| `jugador.vivienda`, `jugador.arriendo`, `jugador.meses_contrato`, `jugador.cuentas_incluidas` | Tipo de vivienda que arrienda (o `nada`), lo que paga al mes a precios de hoy, los meses que le quedan al contrato y si el arriendo trae las cuentas |
| `jugador.vivienda_forma` | La forma de la vivienda que arrienda (o `nada`): la genérica a la que se parece (`'vivienda.pieza'`, `'vivienda.departamento'` o `'vivienda.casa'`). Úsala en vez de `jugador.vivienda` para preguntar si vive en una pieza, un depto o una casa, porque desde D7a hay viviendas con aviso (`vivienda.depto_dos_dormitorios` es un departamento) |
| `jugador.declaracion_pendiente`, `jugador.declaracion_saldo` | Si tiene una declaración de impuestos por aceptar, y su saldo (positivo: devolución; negativo: a pagar) |
| `jugador.declarar()` | Acepta la declaración pendiente: recibe la devolución o paga (solo efectos) |
| `jugador.fondo_pension`, `jugador.pension_estimada` | Lo ahorrado en su cuenta de pensión y la pensión mensual que recibiría si se jubilara hoy, a precios de hoy |
| `jugador.jubilado`, `jugador.pension` | Si ya se jubiló (con `jubilarse()`), y lo que recibió de pensiones el último mes (propia + del Estado) |
| `jugador.pension_universal` | Si pidió la pensión del Estado (PGU) |
| `jugador.jubilarse()` | Convierte su fondo en una pensión mensual para siempre; solo una vez (solo efectos) |
| `jugador.recibir_pension_universal()` | Empieza a recibir la pensión del Estado de su país (solo efectos) |
| `jugador.endeudarse('tipo', monto)` | Pide prestado ese monto (en dinero de los paquetes) con un tipo de deuda de su país (solo efectos) |
| `jugador.deuda`, `jugador.deuda_de('tipo')` | Lo que debe hoy en total, o de un tipo de deuda |
| `jugador.repactar()`, `jugador.puede_repactar` | Repacta las deudas atrasadas que se pueden repactar (solo efectos), y si tiene alguna |
| `jugador.pedir_tarjeta()` | Acepta la tarjeta de crédito que le ofrece su banco: la más simple que le da (solo efectos; revisa antes `jugador.puede_pedir_tarjeta`) |
| `jugador.cargar_tarjeta(monto)` | Compra con la tarjeta ese monto (en dinero de los paquetes); si no pasa (sin tarjeta, sin cupo o bloqueada), lo paga de su cuenta (solo efectos; revisa antes `jugador.puede_cargar_tarjeta(monto)`) |
| `jugador.credito_consumo` | Lo que debe del crédito de consumo del banco de su país (`economia.bancos.consumo`), o 0 |
| `jugador.cuentas_atrasadas` | Las cuentas del mes que no alcanzó a pagar sin línea de crédito (en dinero de hoy), que se pagan el mes siguiente con recargo; 0 si no tiene |
| `jugador.tarjeta_nivel` | Qué tarjeta de crédito del banco tiene: 0 ninguna, 1 la más simple de `economia.bancos.tarjetas`, 2 la que sigue... |
| `jugador.gano_con_dato` | Verdadero si alguien te pasó un dato de la bolsa por dentro y ganaste plata con él (Mercado; para que el que te lo dio te pida su parte) |
| `jugador.puede_pedir_tarjeta` | Si no tiene tarjeta de crédito y su banco le daría alguna hoy |
| `jugador.puede_cargar_tarjeta(monto)` | Si puede pagar ese monto (en dinero de los paquetes, como `sueldo_tipico() * 0.6`) con su tarjeta: tiene una, le alcanza el cupo y no está bloqueada |
| `jugador.cuotas_deudas`, `jugador.moroso` | Lo que pagó en cuotas el último mes, y si está en el registro de morosos |
| `jugador.dejar_trabajo()` | Deja de trabajar y de recibir sueldo (solo efectos) |
| `jugador.trabaja`, `jugador.tipo_trabajo` | Si tiene trabajo; `'dependiente'`, `'honorarios'`, `'informal'` o `nada` |
| `jugador.trabajar_en('área')`, `jugador.trabajar_en('área', 'honorarios')` | Empieza un trabajo en esa área de su carrera, en el cargo que le da su experiencia y con el sueldo de ese cargo. Es un error si no puede (revisa antes `puede_trabajar_en`). Con `jugador.trabajar_en(jugador.area)` cambia de contrato sin perder el cargo (solo efectos) |
| `jugador.puede_trabajar_en('área')` | Si tiene un título de esa carrera (un oficio no lo pide) y cumple los requisitos del área |
| `jugador.area`, `jugador.cargo` | Área y cargo de su trabajo actual (`'carrera.software.cargo.senior'`), o `nada` si no trabaja en su carrera |
| `jugador.cargo_anterior`, `jugador.ultimo_cargo` | El cargo de más abajo en su escalera (`nada` en el inicial), y el cargo actual o el último que tuvo en su carrera |
| `jugador.meses_en_cargo` | Meses de experiencia en el cargo actual |
| `jugador.ultima_area` | El área actual o la última que tuvo (para volver a la misma: `jugador.trabajar_en(jugador.ultima_area)`) |
| `jugador.oficio` | El oficio de su trabajo actual (`'oficio.garzon'`), o `nada` |
| `jugador.meta`, `jugador.meses_bajo_meta`, `jugador.amonestaciones` | En un oficio: cuánto cumplió de la meta el último mes (en %), los meses seguidos bajo la meta y los llamados o amonestaciones que lleva. Los dos últimos se pueden cambiar (`jugador.amonestaciones = 1`, `jugador.meses_bajo_meta = 0`) |
| `jugador.pago_variable` | La comisión, el trato o las propinas del último mes (a precios de hoy) |
| `jugador.nuevo_contrato()` | Un contrato nuevo con el mismo empleador y el mismo equipo (la obra siguiente de la constructora): la antigüedad vuelve a cero (solo efectos) |
| `jugador.desafio('marca')`, `jugador.en_desafio` | Empieza el desafío de este mes en un oficio (solo efectos; ver "Oficios"), y si hay uno en curso |
| `jugador.pedir_aumento(porcentaje)` | Pide un aumento a la persona del evento (su jefe). Sale todo, la mitad o nada (encuesta de PayScale: 39 %, 31 % y 30 %), movido por el desempeño, el respeto del jefe, la economía y lo mucho que pide (más de un 10 % resta). Sube el sueldo base y lo anota en el diario (`diario.pega.aumento_completo`, `_parcial` o `_no`) (solo efectos) |
| `jugador.dias_vacaciones`, `jugador.tomar_vacaciones(días)` | Los días de vacaciones ganados y no tomados (enteros), y tomarlos (solo efectos; tiene que tener esos días) |
| `jugador.pago_vacaciones`, `jugador.cobrar_vacaciones()` | Lo que le pagarían por los días no tomados (de su trabajo o, si ya no trabaja, del último), y recibir ese pago: los días quedan en cero (solo efectos) |
| `jugador.avisar_renuncia(semanas)`, `jugador.renuncio`, `jugador.semanas_para_irse` | Renuncia con aviso: se va en esas semanas (Chile 4, Argentina 2); si ya avisó, y cuántas semanas le quedan. El último día lo hace un evento (`evento.pega.ultimo_dia`) |
| `jugador.abrir_negocio(aporte, forma)`, `jugador.cerrar_negocio()` | Abre un negocio con la persona del evento como socio: pone el aporte (en la moneda de hoy, por ejemplo `precio(sueldo_minimo())`), `'formal'` (una empresa) o `'informal'` (de palabra); y lo cierra de común acuerdo (solo efectos) |
| `jugador.tiene_negocio`, `jugador.negocio_formal`, `jugador.meses_negocio`, `jugador.ganancia_negocio`, `jugador.ganado_negocio`, `persona.es_tu_socio`, `persona.es_tu_pareja` | Si tiene negocio, si es formal, los meses abierto, su parte del último mes y todo lo que ha recibido (en la moneda de hoy), si esa persona es su socio y si es su pareja de hoy (sirve con `semilla('x').testigo.es_tu_pareja`) |
| `jugador.tiene_equipo` | Si trabaja con su equipo armado (jefe y colegas) |
| `jugador.recomendar()` | Recomienda en su equipo a la persona del evento. La contratan con la probabilidad de una entrevista por contacto del país (`exito_entrevista` + `exito_extra` de la forma con `necesita_contacto`; en Chile 55 %): entra a su equipo y lo anota en el diario (`diario.pega.recomendado_entra` o `_no`) (solo efectos) |
| `persona.en_tu_equipo`, `persona.recomendado` | Si esa persona trabaja en tu equipo, y si entró recomendada por ti |
| `jugador.compartir_arriendo()`, `jugador.dejar_de_compartir()`, `jugador.comparte_arriendo`, `jugador.roomies`, `jugador.cabe_roomie`, `persona.vive_contigo` | La persona del evento se viene a vivir con él como roomie y paga su parte del arriendo y los gastos comunes cada mes (se dividen entre él, su pareja y cada roomie; hasta `roomies_max` y una pieza para cada uno, D7a-2); dejar de compartir (con persona, se va esa; sin persona, se van todos); si comparte con alguien; cuántos roomies tiene; si cabe otro; y si esa persona vive con él |
| `jugador.creditos_casa_aprobados`, `jugador.bancos_casa_esperando` | Cuántos bancos le preaprobaron el crédito de la casa que eligió, y cuántos todavía no contestan (D7b-1c) |
| `jugador.hora_medica`, `jugador.lugar_hora` | Si su hora médica es esta semana (o ya pasó sin atenderse), y el lugar de salud de su hora (`nada` si no tiene) (D8-1b) |
| `jugador.con_licencia`, `jugador.licencia_rechazada`, `jugador.tiempo_libre` (o `jugador.tardes_libres`, el nombre de antes), `jugador.traslado` | Si está con licencia médica esta semana, si su licencia está rechazada y todavía puede reclamar (D8-2a), cuántos tiempos libres le quedan este mes y cuántos se lleva el viaje desde su comuna (0 si no trabaja ni estudia) |
| `jugador.causa_licencia` | La causa (id del diagnóstico) de la licencia que tiene esta semana, o `''` si no está con licencia (D8-2c; así la pieza muestra las muletas si fue un accidente) |
| `jugador.invalidez_paso`, `jugador.invalidez`, `jugador.secuela` | El paso de la pensión de invalidez que espera su momento (`'propuesta'`, `'comision'`, `'rechazo'`, `'pega'` o `''`), el grado aprobado (`'parcial'`, `'total'` o `''`) y la secuela que le quedó (`'secuela.x'` o `''`) (D8-3a) |
| `jugador.tiene_ayuda('ayuda.x')`, `jugador.riesgo_caida_casa` | Si tiene esa ayuda técnica de la invalidez (la compró o se la dio el Estado), y su riesgo al año de caerse en la casa según su secuela y su barra de apoyo (0 sin invalidez) (D8-3b parte 3) |
| `jugador.invalidez_en_tramite`, `jugador.pidio_otra_opinion` | Si la pensión está pedida, evaluada o reclamada, y si ya pidió otra opinión (D8-3a) |
| `persona.consultas_contigo` | Cuántas veces esa persona ha atendido al jugador como médico (3 o más: su médico de cabecera) |
| `jugador.diagnosticos_sin_tratar`, `jugador.riesgos_altos` | Cuántos diagnósticos de su ficha no se trata y cuántos riesgos por hábitos tiene altos |
| `jugador.vecinos`, `jugador.denuncias_comuna` | Cuántos vecinos con nombre tiene (0 si no arrienda) y los delitos de mayor connotación social denunciados al año por cada 100 mil habitantes en su comuna (de la `ficha` de la comuna; 0 si no tiene el dato) |
| `jugador.publicar_aviso_roomie()`, `jugador.espera_aviso_roomie`, `jugador.aceptar_roomie()`, `persona.puede_ser_tu_roomie`, `persona.llego_por_aviso` | Roomies desconocidos (D7a-2b): publica "busco roomie" si le sobra una pieza (a las `semanas_aviso_roomie` le escriben `respuestas_aviso_roomie` personas que no conoce, con la parte real de morosos en DICOM); si espera respuestas; la persona del evento (con `respondio_aviso`) se viene a vivir con él si cabe y le alcanza; si esa persona respondió su aviso y puede venirse; y si ese roomie llegó por aviso (solo efectos los que terminan en `()`) |
| `jugador.meses_en_trabajo` | Meses con el empleador actual (la antigüedad; sigue al ascender en la misma empresa) |
| `jugador.contrato` | `'plazo_fijo'` o `'indefinido'` si trabaja con contrato; `nada` a honorarios, informal o sin trabajo (paso 1b) |
| `jugador.meses_para_fin_contrato` | Meses que le quedan a su plazo fijo (0 si vence este mes); -1 sin plazo fijo |
| `jugador.ultimo_sueldo`, `jugador.meses_ultimo_trabajo`, `jugador.tipo_ultimo_trabajo` | El sueldo bruto, la antigüedad y el tipo (`'dependiente'`...) del último trabajo que dejó: sirven para el finiquito o una demanda después de un despido |
| `jugador.herencia_pendiente`, `jugador.recibir_herencia()` | Lo heredado que espera un trámite (a precios de hoy), y el efecto que lo entrega |
| `jugador.desempeno` | Qué tan bien trabaja, 0 a 100. Se puede cambiar en cualquier trabajo (`jugador.desempeno += 5`); en un trabajo de su carrera cuenta para ascender |
| `jugador.puede_ascender`, `jugador.caminos_ascenso` | Si puede ascender ahora, y a cuántos cargos (2 cuando hay que elegir camino) |
| `jugador.puede_ascender_a('cargo')` | Si puede ascender ahora a ese cargo |
| `jugador.ascender()`, `jugador.ascender('cargo')` | Asciende y le suben el sueldo; con dos caminos hay que nombrar el cargo. Es un error si no puede (solo efectos) |
| `jugador.bajar_cargo()` | Vuelve al cargo anterior, con su sueldo (solo efectos) |
| `jugador.en_la_cima` | Si su cargo es el más alto de su escalera |
| `jugador.empresa_tamano`, `jugador.empresa_mayor` | Tamaño de su empresa (`'empresa.tamano.micro'`) y el tamaño siguiente, o `nada` |
| `jugador.tope_de_empresa` | Si está en el cargo más alto que existe en su empresa, aunque su escalera sigue |
| `jugador.empresa_quebro` | Si su empresa quebró y todavía no deja ese trabajo |
| `jugador.cambiar_de_empresa()` | Se va a una empresa más grande de su carrera (o a otra del mismo tamaño si ya es grande), en la misma área y cargo, con el sueldo de allá (solo efectos) |
| `jugador.postular_en('área')`, `postular_en('área', 'honorarios')`, `postular_en('cualquier_trabajo')` | Dice qué trabajo va a buscar: en un área de su carrera (tiene que cumplir sus requisitos) o cualquiera (solo efectos) |
| `jugador.buscar_trabajo('forma')` | Empieza a buscar de esa forma de su país (`'busqueda.forma.portales'`). Si no dijo qué busca, busca cualquier trabajo. Con una forma que necesita contacto, ese conocido queda en `jugador.contacto` (solo efectos) |
| `jugador.puede_buscar_con('forma')` | Si esa forma existe en su país y, si necesita contacto, si tiene a alguien que lo recomiende |
| `jugador.busqueda`, `jugador.busca_en` | La forma con que busca y lo que busca (un área o `'cualquier_trabajo'`), o `nada` |
| `jugador.semanas_buscando`, `.postulaciones`, `.entrevistas`, `.rechazos` | Cómo le va en la búsqueda (0 si no busca) |
| `jugador.entrevista_pendiente`, `jugador.dar_entrevista(puntos)` | Si lo llamaron a una entrevista, y va a ella: los puntos (10 = 10 % más) dicen cómo se preparó (solo efectos) |
| `jugador.tiene_oferta`, `jugador.oferta_area` | Si le ofrecieron un trabajo, y de qué área (`nada` si es fuera de su carrera) |
| `jugador.aceptar_oferta()`, `jugador.negociar_oferta()`, `jugador.rechazar_oferta()` | Acepta (entra a trabajar), pide más sueldo o la rechaza y sigue buscando (solo efectos) |
| `jugador.oferta_negociada`, `jugador.oferta_mejorada` | Si ya pidió más sueldo por esta oferta, y si se lo subieron |
| `jugador.cita_entrevista`, `jugador.dia_de_entrevista` | Si lo citaron a la oficina y todavía no va (D15-3f), y si la cita es esta semana |
| `jugador.oferta_en_persona`, `jugador.oferta_por_correo`, `jugador.correo_en_camino` | Si la oferta abierta se la hicieron en la sala, si va por carta oferta, y si la carta (o la respuesta a lo que pidió) todavía no llega |
| `jugador.ir_entrevista()`, `jugador.faltar_entrevista()` | Entra a la entrevista (las preguntas son en la hoja) o no va: la empresa sigue con otra persona y llega un correo (solo efectos) |
| `jugador.pensar_oferta()`, `jugador.pedir_mas_por_correo()` | La oferta en persona pasa a carta por correo; o, con la carta, pide más sueldo y la respuesta llega por correo la semana siguiente (solo efectos) |
| `jugador.contacto` | Quien lo recomienda (otra persona, vista desde el jugador), o `nada` |
| `jugador.dejar_de_buscar()` | Borra la búsqueda (solo efectos). También se borra sola al quitar la marca `buscando_trabajo` |
| `jugador.meses_cotizados` | Meses en que cotizó para su pensión (con contrato). Los meses sin trabajo o informales no suman |
| `jugador.sueldo`, `jugador.sueldo_liquido` | Sueldo bruto de hoy y líquido de la última liquidación (0 si no trabaja) |
| `sueldo_minimo()`, `sueldo_tipico()` | Sueldos de referencia del país del jugador, en dinero de los paquetes (para usar en `trabajar`) |
| `sueldo_titulo()` | Lo que paga el mercado según su mejor título: el típico por el `sueldo_relativo` del nivel (o por `relativo_sin_titulo`), nunca menos que el mínimo |
| `cambiar_inflacion('economia.inflacion.x')` | Pasa el país del jugador a ese régimen (por ejemplo, en una crisis). Todo país debe definir los regímenes que usan los eventos (solo efectos) |
| `semilla('id').activa`, `.despierta`, `.fuerza`, `.testigos` | La semilla abierta de ese tipo; `fuerza` se puede cambiar |
| `semilla('id').testigo` | El primer testigo vivo de la semilla (otra persona, vista desde el jugador: `semilla('id').testigo.rencor`), o `nada` |
| `semilla('id').cerrar` | Cierra la semilla (solo efectos) |
| `plantar('id')` | Planta una semilla nueva (solo efectos). Si el personaje ya tiene abierta una del mismo tipo, no planta otra: la existente gana la `fuerza` del tipo (máximo 100) |
| `plantar('id', persona)` | Igual, con esa persona como testigo: `plantar('semilla.presto_plata_amigo', jugador.amigo)`. Así el evento de la semilla, años después, sabe de quién se trata (`semilla('id').testigo`). Si la planta una acción (`acciones/`), la carta de la semilla dice en su sello "Viene de" la acción que hiciste. La carta del evento lo muestra: bajo la opción dice "Lo va a notar Pedro" y, cuando la semilla despierta, "Te miran: Pedro". Si el evento tiene alguna opción con `plantar`, lleva el sello "Esto se recuerda" |
| `diario('clave')` | Escribe en el diario (solo efectos) |
| `jugador.tiene_celular`, `jugador.tiene_app('app.x')` | Si tiene celular, y si tiene esa app instalada |
| `jugador.dar_celular()`, `jugador.perder_celular()` | Recibe un celular nuevo con las apps de fábrica (reemplaza al que tenía), o lo pierde con sus apps (solo efectos) |
| `jugador.instalar_app('app.x')`, `jugador.desinstalar_app('app.x')` | Instala o borra una app; sin celular es un error (solo efectos) |
| `jugador.tiene_correo`, `jugador.correos`, `jugador.correos_sin_leer` | Si tiene cuenta de correo, cuántos correos tiene y cuántos no ha leído |
| `jugador.mensajes_sin_leer` | Cuántos mensajes de Mensajito no ha visto (ver "Mensajito" más abajo) |
| `jugador.crear_correo()`, `jugador.recibir_correo('correo.x')` | Crea su cuenta de correo, y le hace llegar un correo (sin cuenta, no llega) (solo efectos) |
| `noticia_reciente('noticia.x')`, `noticia_reciente('noticia.x', semanas)` | Si esa noticia salió en el país del jugador (de todo el país o de su ciudad) hace menos de esas semanas (8 si no se dice). Sirve en eventos, semillas y objetos de la escena |
| `abrir_causa('causa.x')`, `abrir_causa('causa.x', persona)` | Abre una causa del país del jugador en su primera etapa, con esa persona como la otra parte (la expareja). Si ya hay una abierta de ese tipo, no abre otra (solo efectos) |
| `causa('causa.x')` | La causa de ese tipo del jugador (la abierta, o la última que terminó). Datos: `existe`, `abierta`, `etapa` (id, o `''`), `semanas_en_etapa`, `lista` (se cumplió el plazo de la etapa), `resultado` (o `nada`), `monto` (se puede cambiar), `rit`, `contraparte` (la otra persona, o `nada`). Acciones: `avanzar()`, `ir_a('etapa')`, `cerrar('resultado')` |
| `causa_en('causa.x', 'etapa')` | Si la causa está abierta, en esa etapa, y ya se cumplió su plazo |
| `causas_abiertas()` | Cuántas causas abiertas tiene el jugador (para la carta del tribunal en la escena) |
| `jugador.union`, `jugador.conyuge` | La unión ante la ley (`'union.chile.matrimonio'`...) y con quién, o `nada` |
| `jugador.separado`, `jugador.viudo` | Unido ante la ley con alguien que ya no es su pareja; su cónyuge murió |
| `jugador.unirse('union.x')`, `jugador.terminar_union()` | Se casa o firma la unión civil con su pareja (la unión debe estar en `uniones_civiles` de su país y no puede estar unido con otra persona); termina la unión ante la ley, para los dos (solo efectos) |
| `jugador.puede_unirse_por_ley` | Si su país tiene `uniones_civiles` y no está unido con nadie |
| `jugador.pedir_matrimonio()`, `jugador.cerrar_pedida()` | Se lo pide a su pareja (JD2a, `Life.ProposalRules`): contesta según su cariño, confianza y rencor, si ya hablaron del futuro (`pareja.hablaron_futuro`), el anillo y si fue frente a la familia. La respuesta queda en una marca (`pareja.respuesta.si`, `.todavia_no` o `.no`) y, si no fue sí, la razón (`pareja.razon.*`), que los textos muestran con `{razon_pedida}`. `cerrar_pedida()` borra lo elegido y la respuesta (solo efectos) |
| `jugador.pedir_hora_matrimonio(semanas)`, `jugador.cancelar_matrimonio()`, `jugador.semanas_para_matrimonio` | Reserva o suspende la hora para casarse; cuántas semanas faltan (0 o menos: ya es el día) o `nada` |
| `jugador.elegir_bienes('separacion')`, `jugador.repartir_bienes()`, `jugador.regimen_bienes` | El régimen de bienes (`sociedad_conyugal`, `separacion`, `gananciales` o `comunidad`), justo después de `unirse`; sin argumento usa el que quedó en la marca `pareja.bienes.*`. `repartir_bienes()` va antes de `terminar_union()` y reparte lo que juntaron desde la unión (`Life.PropertyRegimeRules`) |
| `ley('ley.x')` | Valor de una ley en el país del jugador (ver Leyes) |
| `cambiar_ley('ley.x', valor)` | Cambia una ley del país del jugador durante la partida (solo efectos) |

### Relaciones

Cada persona siente algo por cada otra: **cariño, confianza, respeto y rencor**, de 0 a 100 y por separado. No es simétrico: lo que tu madre siente por ti no es lo que tú sientes por ella. En el lenguaje se lee en la otra persona, y es lo que **ella siente por quien se llegó a ella**:

| Escribes | Qué es |
|---|---|
| `jugador.madre.carino`, `.confianza`, `.respeto`, `.rencor` | Lo que la madre siente por el jugador (sirve en `padre`, `pareja`, `amigo`, `colega`, `rival`, `ex` y `semilla('id').testigo`). Se pueden cambiar: `jugador.pareja.rencor += 15`. Siempre quedan entre 0 y 100. `jugador.carino` es un error: el jugador no siente por sí mismo |
| `jugador.amigo`, `jugador.colega`, `jugador.rival`, `jugador.ex` | La persona más cercana con ese lazo, o `nada`: el amigo que más cariño le tiene, el colega que más lo respeta, el rival con más rencor, el ex con más cariño |
| `jugador.amigos` | Cuántos amigos vivos tiene |
| `jugador.conocer('amistad')`, `('colega')`, `('rival')` | Llega alguien nuevo con ese lazo, del mismo lugar y de edad parecida (casi la misma en el colegio, hasta 8 años de diferencia de adulto) (solo efectos) |
| `jugador.colega.vincular('amistad')` | Cambia el lazo con esa persona, en ambos sentidos; lo que sienten se mantiene (solo efectos) |
| `jugador.amigo.alejarse()` | Deja de ser amigo (o colega, rival); lo que siente se mantiene (solo efectos) |
| `persona.quiere_amistad` | Hay química para una amistad con el jugador (ella lo quiere 60 o más y él también, o vivieron 2 momentos juntos) y todavía no hay lazo (o solo el de colegas). Con eso llegan las invitaciones (D4b) |
| `jugador.amigo.vinculo` | `'amistad'`, `'colega'`, `'rival'`, `'ex'` o `nada` |
| `persona.en_que_anda` | En qué anda alguien que nadie juega (D4a2): `'trabaja'`, `'busca_pega'`, `'estudia'`, `'jubilado'`, `'nada'`, o `nada` si el juego todavía no la mira (o es el jugador). `persona.trabaja` dice si tiene una de las pegas que existen enteras en el juego |
| `persona.cumple_esta_semana` | Si esta semana es su cumpleaños |
| `persona.lazo` | Qué era para el jugador quien murió: `'madre'`, `'padre'`, `'pareja'`, `'hijo'`, `'hermano'`, `'abuelo'`, `'amistad'`, `'rival'`, `'ex'`, `'jefe'`, `'colega'` o `'conocido'` (vacío si no hay duelo) |
| `persona.peso_duelo`, `persona.semanas_desde_muerte` | Cuánto pesó esa muerte al llegar (0 a 100), y cuántas semanas van desde que murió (-1 si vive) |
| `persona.aliviar_duelo(n)` | Efecto: acompañarse acorta el duelo `n` semanas; con `n` negativo (encerrarse) lo alarga |
| `jugador.buscar_trabajo('busqueda.forma.contactos', persona)` | Busca trabajo con la recomendación de esa persona (sin la persona, la recomienda el conocido que más lo quiere) (solo efectos) |
| `jugador.etapa_pareja` | En qué van con su pareja (D4d1): `'saliendo'` (se están conociendo), `'pololeo'` (pareja formal, cada uno en su casa), `'convive'` (viven juntos: comparten la comida, los gastos y la herencia), o `nada` sin pareja. Una pareja de antes de D4d1 (o de la gente que nadie juega) vive junta. Casarse o unirse (`jugador.unirse`) es aparte: los deja viviendo juntos |
| `jugador.semanas_en_etapa` | Semanas desde que empezaron la etapa de hoy |
| `jugador.vive_con_pareja` | Si vive con su pareja: lo que piden los hijos, las cuentas de la casa, la suegra en la casa |
| `jugador.crianza` | Con quién se cría: `"padres"`, `"con_abuelos"`, `"familia"` o `"residencia"` (ver "Familia al nacer") |
| `jugador.padres_juntos` | Verdadero si su mamá y su papá viven y siguen siendo pareja |
| `jugador.vive_con_mama`, `jugador.vive_con_papa` | Verdadero si vive con ese papá o mamá (tuición o cuidado compartido); falso si se cría con familia o en residencia |
| `jugador.abuelos_vivos` | Cuántos abuelos vivos tiene (papás de su mamá y de su papá) |
| `persona.hito_hermano` | Con un hermano, medio hermano o hermanastro vivo: `'compiten'`, `'se_toleran'` o `'aliados'` (ver "De rivales a aliados"); `nada` con el resto |
| `persona.vive_bajo_tu_techo`, `persona.es_hermanastro` | Si vive en tu misma casa, y si es hijo de la pareja de tu mamá o tu papá |
| `persona.es_conocido` | Si esa persona es solo un conocido tuyo (todavía no es amistad, familia ni pareja) |
| `jugador.comparte_pieza`, `persona.comparte_pieza_contigo` | Si duermes en la misma pieza con algún hermano, y si esa persona es quien duerme contigo (ver "Tu pieza") |
| `jugador.hermanastro` | Su hermanastro o hermanastra mayor vivo: hijo de la pareja nueva de su mamá o su papá (`nada` si no tiene) |
| `jugador.en_viudez`, `jugador.semanas_viudez` | Si su última pareja murió y no tiene otra (aunque no estuvieran casados), y hace cuántas semanas (0 si no) |
| `persona.te_puede_gustar` | Si el jugador podría invitarla a salir: los dos sin pareja, no son familia, al jugador le puede gustar por su orientación, y tienen edad (desde los 14; un menor solo con otro menor de hasta 2 años de diferencia). Si a ella le gusta el jugador no se sabe hasta preguntar |
| `persona.manda_en_tu_area` | Si trabaja en tu misma empresa y en tu misma área con un cargo más alto que el tuyo (D4b2): quien te puede recomendar para un ascenso |
| `persona.sabe_de_lo_tuyo` | Si trabaja en una pega del juego de la misma carrera u oficio en que trabajas o que estudias (D4b2): quien te puede dar un consejo que sirve |
| `jugador.gente_interesante_conocida` | Cuántas personas interesantes de su horario ya conoce (conversaron al menos una vez; D4b2) |
| `jugador.ramos_con_preguntas` | Cuántos ramos de su curso tienen preguntas reales en `preguntas/` (D5a). Con 1 o más se estudia con preguntas y no con "Repasar" |
| `jugador.prueba_con_preguntas` | Si la prueba anunciada es de un ramo con preguntas: entonces se prepara estudiando ese ramo y no con "Estudiar para la prueba" |
| `jugador.recuperativa` | Si la prueba que viene es una recuperativa (faltó el día de la prueba) |
| `jugador.tardes_de_estudio` | Cuántas tardes estudió con preguntas este año escolar |
| `jugador.copiando` | Si piensa copiar en la prueba anunciada (D5a3) |
| `jugador.pillado_copiando` | Si lo pillaron copiando en la última prueba (nota mínima), hasta que anuncien la siguiente |
| `jugador.faltas` | Los días de clases que faltó este año sin estar enfermo (la cimarra) |
| `jugador.asistencia` | Su asistencia del año que va, de 0 a 100 |
| `jugador.copiar_en_prueba()` | Va a copiar en la prueba anunciada (solo efectos, con `jugador.prueba_anunciada`). Al rendirla, 30 % de que lo pillen: la prueba queda con la nota mínima, la marca `pillado_copiando` y `diario.notas.pillado_copiando`. Si no, la nota sube 1 punto (en la escala de 1 a 7), pero el dominio del ramo no: no aprendió |
| `jugador.entrega_pendiente`, `jugador.numero_entrega`, `jugador.entregas_del_ramo` | El ramo con proyecto cuya entrega ya toca (`''` si ninguna), qué número de entrega es (1 en adelante, 0 si no toca) y cuántas tiene ese ramo en el semestre (D5a4) |
| `jugador.entregar(esfuerzo)` | Hace la entrega que toca, con un esfuerzo de -1 a 2 (solo efectos, con `jugador.entrega_pendiente`) |
| `jugador.con_tareas`, `jugador.tarea_pendiente`, `jugador.tarea_postergada`, `jugador.tareas_del_mes` | Si su cargo es de una carrera con tareas, la tarea que ya venció y no ha hecho (`''` si ninguna), si esa tarea ya la dejó para después una vez y cuántas tareas tiene este mes (D5b) |
| `jugador.hacer_tarea('forma')` | Hace la tarea que toca: `'calma'`, `'rapido'`, `'ayuda'`, `'dejar'` o `'saber'` (solo efectos, con `jugador.tarea_pendiente`) |
| `jugador.tarea_con_preguntas` | Si la tarea que toca trae `temas`, para ofrecer resolverla con lo que sabes (D5b2) |
| `jugador.pedir_ascenso()`, `jugador.pedir_ascenso('cargo')` | Pide el ascenso: tu jefa dice que sí según cómo te ve y cuánto te respeta, y si dice que sí asciendes ahí mismo; devuelve si dijo que sí (solo efectos, con `jugador.puede_ascender`) |
| `jugador.cursa('ramo')`, `jugador.semestre_carrera` | Si ese ramo está en la malla del semestre que cursa, y qué semestre del plan cursa (0 si no estudia) |
| `jugador.electivo`, `jugador.elegir_electivo('área')` | El área de su electivo de especialidad (`''` si no eligió) y elegirla (solo efectos; un área de su carrera, una sola vez) |
| `jugador.puntaje_paes`, `jugador.puntaje_nem`, `jugador.puntaje_ranking`, `jugador.veces_paes` | El promedio de sus mejores puntajes en las pruebas obligatorias (lo que se compara con el mínimo para postular, 0 si nunca la dio), su NEM, su ranking y cuántas veces dio la PAES (D5a5) |
| `jugador.alcanza('nivel')`, `jugador.ponderado('nivel')` | Si le alcanza el puntaje para entrar a ese nivel de carrera (sí si el nivel no pide) y su puntaje ponderado para ese nivel |
| `jugador.rendir_paes(preparación)` | Da la PAES con una preparación de 0 a 3 (solo efectos; solo en un país con `admision`) |
| `jugador.taller` | El taller del colegio en que va este año (`'actuacion'`, `'musica'`, `'futbol'`), o `''` si no va a ninguno (D5a3b) |
| `jugador.inscribir_taller('id')` | Se inscribe en ese taller por este año (solo efectos): debe existir `actividad.taller.<id>` en `actividades/`. Ocupa dos tardes libres de lunes a viernes de su horario (las vacías o de tiempo muerto; primero martes y jueves) y pone la marca `hizo_taller_<id>`, que queda para siempre (para caminos de más adelante). Al cerrar el año escolar el taller se borra y se vuelve a elegir. Los momentos del taller llevan `"actividad": "actividad.taller.<id>"`, así solo pasan si el taller está en su horario |
| `jugador.postular_centro('cargo')` | Postula en una lista al centro de alumnos (solo efectos): `'presidencia'`, `'tesoreria'` o `'secretaria'`. Pone la marca `lista_centro_alumnos`. A las 3 semanas vota el colegio (`Education.StudentCouncilSystem`): gana según el cariño que le tiene su curso (en promedio) y su extraversión; la presidencia cuesta más. Si gana, quedan las marcas `fue_centro_alumnos` y `fue_centro_alumnos_<cargo>`, y en el diario `diario.centro.gano.<cargo>` (o `diario.centro.perdio`). Es por un año: al cerrar el año escolar se borra |
| `jugador.cargo_centro`, `jugador.resultado_centro`, `jugador.en_campana` | El cargo al que postuló este año (`''` si no), cómo le fue (`'gano'`, `'perdio'` o `''` mientras no votan) y si está en campaña (postuló y todavía no votan) |
| `jugador.faltar(n)` | Falta `n` días de clases (1 a 5) sin estar enfermo, como en la cimarra (solo efectos): suman a `jugador.faltas`, cuentan para la `asistencia_minima` y el dominio de cada ramo baja 1 por día (se perdió la clase) |
| `persona.hay_quimica` | Si hay química entre el jugador y esa persona aunque alguno tenga pareja (D4d2): los dos adultos, no son familia ni pareja entre ellos y se pueden gustar los dos. La usan la tentación y los celos con razón |
| `persona.pueden_salir` | `persona.te_puede_gustar` y además a ella le puede gustar el jugador. Lo usan `acepta` y los momentos en que te invitan |
| `jugador.salir_con()` | Empiezan a salir con la persona del evento o la acción (revisa antes `persona.pueden_salir`; si eran ex, dejan de serlo) (solo efectos) |
| `jugador.pololear()`, `jugador.convivir()` | Pasan a pololear o a vivir juntos, los dos (la pareja se viene a su casa). Si ya estaban más adelante no cambia nada (solo efectos) |
| `jugador.formar_pareja()` | Crea una pareja de la nada que ya vive con él. **Ningún evento lo usa** (regla de Isaias: nada inventado); queda para las pruebas y para la gente que nadie juega (solo efectos) |
| `jugador.madre.nueva_pareja()`, `jugador.padre.nueva_pareja()` | Tu mamá o tu papá (gente que nadie juega) empieza con una pareja nueva, del género que le atrae: en Tu gente sale como padrastro o madrastra. Falla si se usa con el jugador, que forma pareja solo saliendo con alguien (solo efectos) |
| `jugador.criarse_con('familia')`, `jugador.criarse_con('residencia')` | Pasa a criarse con su familia (abuelos o tíos) o en una residencia, cuando se queda sin papás que lo cuiden (solo efectos) |

Al empezar, sin que haya pasado nada: madres o padres e hijos sienten cariño 75, confianza 65, respeto 55; hermanos 60, 55, 45; la pareja 75, 60, 55; cualquier otra persona 30, 30, 30; nadie siente rencor. Un amigo nuevo empieza con cariño 55, un colega con respeto 50 y un rival con rencor 45. Al terminar una pareja (no al morir), quedan como ex con lo que sentían.

El tiempo también cambia las relaciones, una vez al mes: el rencor baja 1 punto (2 si la persona es amable, con amabilidad 60 o más), y una amistad pierde 1 punto de cariño cada 4 meses (hasta 25) si nada la alimenta. Juntarse, ayudar y pedir perdón son eventos de los paquetes.

Se irán sumando datos (colegio, empresas) a medida que lleguen esos sistemas.
