# Fuentes del paquete de Argentina

Primera versión (A2). **Todos los valores son de memoria y están por verificar** con las fuentes oficiales en la tarea A4 (calibración con la EPH del INDEC). Se marcan las simplificaciones.

| Dato | Fuente | Nota |
|---|---|---|
| La Matanza: cerca de 1.838.000 habitantes, el partido más poblado del conurbano | INDEC, Censo 2022, de memoria | Peso de nacimiento en miles. Nivel de hogar de 10 a 60 (más pobreza que el promedio del país). Por verificar |
| Nadie nace en Argentina por azar todavía | Decisión de diseño | `peso_nacimiento: 0` hasta que A3 agregue los eventos de vida (escuela, primer trabajo). Se juega eligiéndola |
| Nombres y apellidos más comunes | Registro Nacional de las Personas (RENAPER), de memoria | Mezcla de nombres de bebés recientes y de la generación de los padres. Un solo apellido (el del padre), como es lo habitual |
| Etapas educativas: jardín maternal (0 a 3), jardín de infantes (sala de 3), salas de 4 y 5 obligatorias, primaria de 6 años y secundaria de 6 años, obligatoria | Ley de Educación Nacional 26.206 y Ley 27.045 (sala de 4 obligatoria) | Así es en la Provincia de Buenos Aires; en otras provincias la primaria dura 7 años |
| Mortalidad: esperanza de vida cerca de 79 años las mujeres y 73 los hombres; mortalidad infantil cerca de 8 por mil | INDEC y Ministerio de Salud (DEIS), de memoria | Simplificación: la tabla de Chile × 1,3 desde los 15 años y × 1,15 en la niñez. Por reemplazar con la tabla de vida del INDEC |
| Voto desde los 16 (obligatorio de 18 a 70) | Ley 26.774 (2012) | `ley.edad_voto` 16. El voto de 16 y 17 es optativo (simplificado) |
| Matrimonio igualitario (2010), adopción por parejas del mismo sexo, identidad de género sin trámite judicial (2012), DNI no binario (2021) | Leyes 26.618 y 26.743, Decreto 476/2021 | Menores de edad pueden cambiar su género con sus representantes: `ley.identidad_genero_edad_min` 0 |
| Interrupción voluntaria del embarazo a pedido hasta la semana 14 | Ley 27.610 (2020) | `ley.aborto` `a_peticion` |
| Jubilación a los 65 los hombres y 60 las mujeres, con 30 años de aportes | Ley 24.241 | |
| Jubilación de reparto (ANSES): PBU (prestación básica universal) + 1,5 % del sueldo promedio de los últimos 10 años por año de aportes; mínima garantizada | Ley 24.241 y movilidad de la ANSES, de memoria | Simplificación: la PC y la PAP juntas como 1,5 % por año. Montos de fines de 2024 (PBU cerca de $112.000, mínima cerca de $245.000, sin bono). Por verificar |
| PUAM: 80 % de la jubilación mínima, desde los 65, para quien no tiene jubilación propia | Ley 27.260 (2016) | `pension_universal` con `completa_hasta: 0` |
| Monotributistas: aportan, pero en el juego todavía no suman años de aportes | Simplificación | Se resuelve en A3 junto al monotributo |
| Recibo de sueldo: jubilación 11 %, ley 19.032 (PAMI) 3 % y obra social 3 %, con tope de la base imponible (cerca de $2.600.000) | Ley 24.241, Ley 19.032, Ley 23.660 | Por verificar el tope |
| Impuesto a las Ganancias (cuarta categoría): se empieza a pagar con sueldos brutos cerca de $1.800.000; tramos de 5 % a 35 % | Ley 27.743 (2024), de memoria | Tramos simplificados sobre el sueldo después de descuentos. No hay declaración anual (lo retiene el empleador). Por verificar |
| Monotributo: cuota fija según la categoría | AFIP/ARCA | Simplificado como 6 % de lo facturado |
| Salario Mínimo, Vital y Móvil cerca de $271.571 (fines de 2024); sueldo típico registrado cerca de $800.000 brutos | Consejo del Salario; INDEC, de memoria | Ajustes cada 3 meses (`reajuste_meses`). Por verificar |
| Deciles del ingreso de la ocupación principal, cuarto trimestre de 2024 (31 aglomerados): hasta $120.000, $240.000, $350.000, $450.000, $580.000, $700.000, $800.000, $1.000.000, $1.500.000 y más (10 % cada uno); mediana $580.000 | [INDEC, Evolución de la distribución del ingreso (EPH), cuarto trimestre de 2024, cuadro 5.1](https://www.indec.gob.ar/uploads/informesdeprensa/ingresos_4trim24D779BFC8BE.pdf) | `economia.ingresos_del_pais` (D15-3h4). Se eligió el cuarto trimestre de 2024 porque los montos del paquete de Argentina son de fines de 2024 (el mínimo de $271.571) |
| Inflación alta y persistente (20 % a 50 % la mayor parte de 2007-2017, más de 100 % en 2023) e hiperinflación de 1989-1990 | INDEC, IPC, de memoria | Regímenes `estable` (5 % a 15 %), `alta` (20 % a 50 %, inicial), `muy_alta` (50 % a 120 %) y `hiper` (150 % a 300 %, rara). Recesiones más frecuentes que en Chile |
| Argentina le quitó ceros a su moneda cuatro veces: 2 en 1970 (Ley 18.188), 4 en 1983 (peso argentino), 3 en 1985 (austral, Decreto 1096/85) y 4 en 1992 (peso, Decreto 2128/91: $1 = 10.000 australes). Trece en total. En 2025 se presentó un proyecto para sacarle tres más | [Decreto 2128/1991](https://www.argentina.gob.ar/normativa/nacional/decreto-2128-1991-7384/texto); [BCRA, emisiones anteriores](https://www.bcra.gob.ar/billetes-y-monedas-emisiones-anteriores/); [MDZ](https://www.mdzol.com/dinero/cuantos-ceros-le-saco-argentina-su-moneda-n1581876); [BAE Negocios, julio de 2025](https://www.baenegocios.com/economia/Adios-al-peso-Presentan-un-proyecto-para-cambiar-la-moneda-en-Argentina-20250702-0025.html) (leídos en el buscador) | `quitar_ceros`: 3 ceros, como en 1985 y en el proyecto de 2025. Se quitan cuando las cosas cuestan 100 veces lo de hoy: **estimación**, porque la ley no fija un punto |
| Alquiler en La Matanza: cerca de $320.000 al mes por un departamento de 2 ambientes; la habitación ($170.000) y la casa ($480.000) se estimaron con la misma proporción que en Puente Alto | Portales de alquiler (2024), de memoria | `arriendos` de la comuna. Por verificar con avisos reales |
| Contrato de alquiler: 24 meses, un mes de depósito y ajuste cada 3 meses (desde 2023 el contrato es libre y esto es lo más común) | De memoria | `economia.vivienda`. Por verificar |
| Gastos del mes en pesos (servicios, transporte con SUBE, hijos) | Canasta básica del INDEC, de memoria | Estimaciones por calibrar |
| Supermercado: canasta básica alimentaria $239.058 por adulto equivalente al mes (Gran Buenos Aires, septiembre de 2026) | [INDEC, Valorización mensual de la CBA y la CBT, octubre de 2026](https://www.indec.gob.ar/uploads/informesdeprensa/canasta_10_26DA5CEEFE06.pdf) | `compra.basica`. Se cobra igual a cada adulto (el INDEC cuenta 1,00 a un hombre de 30 a 60 años y 0,77 a una mujer): por afinar |
| "Lo justo" ($193.481) y "con antojos" ($284.635) | Misma proporción que en Chile (la canasta del INDEC no separa los ultraprocesados) | Estimación por verificar |
| Hijos en la compra: 0,68 de un adulto | Promedio de la tabla de adulto equivalente del INDEC (Cuadro 4) entre 0 y 17 años, niñas y niños | `factor_hijo: 0.68` |
| Celular prepago $8.000 por 30 días (Tuenti Combo GO, 4,5 GB) y "plan mensual" $18.300 (Tuenti Combo Max, 18 GB) | [tuenti.com.ar/combos](https://www.tuenti.com.ar/combos), revisado el 2026-11-11 | `servicio.celular.prepago` y `servicio.celular.plan` (el segundo también es prepago: falta un abono con factura con precio de lista) |
| Transporte con SUBE registrada desde el 1-11-2026: colectivo de la Ciudad de 3 a 6 km $1.062,70 y subte $1.887,86 por viaje. Al mes se cuentan 44 viajes (ida y vuelta, 22 días hábiles): colectivo $46.759 y subte $83.066 | [Infobae, 01-11-2026](https://www.infobae.com/economia/2026/11/01/a-partir-de-hoy-suben-los-boletos-de-colectivos-y-subtes-cuales-seran-las-nuevas-tarifas/) | `servicio.transporte.bus` y `servicio.transporte.bus_y_metro` (se cuenta solo el subte; falta el descuento de la Red SUBE al combinar); a pie, $0 |
| Internet de la casa: fibra básica $21.000 al mes (Personal 300 Mbps) y fibra rápida $33.696 (Personal 1 Gbps) | [iProfesional, precios de septiembre de 2025](https://www.iprofesional.com/tecnologia/437578-planes-de-internet-desde-15-999-opciones-baratas-para-el-hogar-en-2025) | `servicio.internet.basico` y `servicio.internet.rapido` (por actualizar a precios de 2026). `gasto.argentina.servicios` baja de $80.000 a $59.000 al sacar el internet (estimación) |
| Cuentas de luz, agua y gas (`servicio.cuentas`), sin subsidio. **Normal $174.796**: las cuentas típicas del IIEP-UBA de julio de 2026 (luz $68.210 por 265 kWh, agua $41.724 y gas $64.862 por 60,5 m³). **Cuidando $97.383**: luz 150 kWh a $153,935 más el cargo fijo de $1.674,55 ($24.765), agua típica ($41.724) y gas 30 m³ a $276,27 más el cargo fijo de $22.606,14 ($30.894), sin impuestos. **Sin cuidar $232.303**: lo normal más el doble de luz (265 kWh más a $153,935) y de gas (60,5 m³ más a $276,27) | [Informe IIEP-UBA, julio de 2026](https://economicas.uba.ar/iiep/wp-content/uploads/INFORME-IIEP-JULIO-2026.pdf), [Infobae, 01-07-2026 (cuadros tarifarios)](https://www.infobae.com/economia/2026/07/01/aumentos-de-luz-y-gas-publicaron-los-nuevos-cuadros-tarifarios-y-prorrogaron-las-bonificaciones-por-subsidios/), [iProfesional, 05-02-2026 (gas por m³)](https://www.iprofesional.com/economia/447512-el-gas-tambien-sube-para-quienes-tienen-subsidio-tarifas-aumentan-hasta-94-por-ciento) | Reemplaza `gasto.argentina.servicios`. Sin los subsidios por ingreso (falta modelarlos) |
| Aporte a la casa de la familia (`gasto.argentina.aporte_casa`): lo decide el jugador mientras vive con su familia y trabaja. Nada, la décima parte, la cuarta parte o la mitad de su sueldo líquido | Decisión del jugador (eventos `evento.aporte_a_la_casa` y `evento.revisar_aporte_a_la_casa`) | Reemplaza el monto fijo estimado de $80.000 |
| Jardín de los hijos (`servicio.jardin_hijos`, por cada hijo de 0 a 3 años en casa): en casa $0; jardín público $0; jardín maternal privado $210.000 al mes | Jardín maternal privado medio en CABA, sala de 1 año, jornada completa: estimación de hacecuentas.com con un relevamiento de julio de 2026 | Estimación de un sitio de cálculo, por cambiar si aparece una encuesta. Elegido por el jugador en `evento.elegir_jardin_hijos` |
| Colegio de los hijos (`servicio.colegio_hijos`, por cada hijo de 4 a 17 años en casa): escuela pública $0; privada con mucho aporte del Estado $35.695; privada con poco aporte $165.127 al mes | Cuotas tope de los colegios privados con subsidio estatal en CABA, nivel inicial y primario, julio de 2025 (BAE Negocios, 25-06-2025): "entre $35.695 y $165.127, según el nivel de aporte estatal" | Faltan los colegios privados sin subsidio (no hay un promedio publicado). Reemplaza el monto fijo estimado de $150.000 por hijo. Falta: ropa, salud y pañales por hijo (la comida ya está en la compra) |
| Gastos personales: siguen como gasto fijo estimado (`gasto.argentina.personales`, $90.000) | La ENGHo 2017-2018 del INDEC solo publica porcentajes (GBA: vestuario 5,9 %, recreación 8,3 %, restaurantes 7,4 %, bienes y servicios varios 4,9 % del consumo), no montos | Pendiente: montos en pesos desde los microdatos de la ENGHo |
| Plan con muchos gigas $70.406 (Personal 50 GB) | [iProfesional, febrero de 2026](https://www.iprofesional.com/servicios/447190-ni-claro-ni-personal-cual-es-empresa-celular-mas-barata-argentina-2026): precio de promoción por portabilidad | `servicio.celular.plan_ilimitado`. Por verificar con el precio de lista |
| Deudas: préstamo personal y tarjeta de crédito con tasas muy altas (60 % y 80 % al año); figurar en el Veraz | Banco Central (BCRA), de memoria | Tasas nominales: con la inflación, la tasa real es más baja. Prescripción de 5 años (Código Civil y Comercial, art. 2560) |
| Un crédito con más de un año de atraso es "irrecuperable" (situación 5) y el banco lo previsiona al 100 %: lo da por perdido | BCRA, normas de previsiones mínimas por riesgo de incobrabilidad, de memoria | `meses_para_castigo` 12: desde ahí la deuda no suma intereses y el descubierto se cierra. Para refinanciar, el banco pide ingresos (`repactar_con_trabajo`). Por verificar |
| Herencia: se responde por las deudas solo con lo heredado | Código Civil y Comercial, art. 2317 | `beneficio_inventario` true. La porción de la pareja es igual a la de cada hijo (`porciones_pareja` 1) |
| Herencia con testamento: con hijos, la porción legítima es dos tercios y queda un tercio de libre disposición (con padres o cónyuge, la mitad) | Código Civil y Comercial, arts. 2444 y 2445 | `libre_disposicion` 0,3333: quien deja testamento le deja ese tercio al hijo o nieto que más quiere. Simplificado: sin hijos se usa el mismo tercio |
| Tu testamento (idea 18): por acto público ante escribano y dos testigos, u ológrafo (escrito, fechado y firmado de puño y letra, sin costo) | Código Civil y Comercial, arts. 2477 y 2479; aranceles del Colegio de Escribanos de la Ciudad de Buenos Aires (testamento por acto público desde $765.000, noviembre de 2025) | `testamento.formas` escribano `costo` 582000 = $765.000 llevados a precios de fines de 2024 con la inflación del INDEC de ese año (~31 %): **estimado**. Ológrafo `costo` 0 y se firma en casa. `fundaciones`: tipos de causa, sin nombrar instituciones reales |
| Cuánta gente deja testamento | No encontramos cifra argentina | `con_testamento` 0,1: **estimado** |
| Derecho de representación | Código Civil y Comercial, art. 2427 | Los hijos de un hijo que murió antes se reparten su parte |
| Hogares dueños de la vivienda y el terreno: 61,7 % | INDEC, EPH, Indicadores de condiciones de vida de los hogares, primer semestre de 2026 | `casa_propia` 0,617 desde los 30 años, sin separar por edad: **estimado** (no encontramos el cuadro por edad del jefe de hogar; los mayores suelen ser más dueños) |
| Con pareja, la mitad de la casa es de la pareja | Comunidad de gananciales, CCyC art. 498 | A la herencia entra la mitad de la casa |
| Menor de edad que hereda: administra quien tiene la responsabilidad parental | CCyC art. 685 | Lo heredado queda guardado y se entrega a los 18 años |
| Empresas: más micro y pequeñas empresas que en Chile, y más quiebras | Estimación de memoria | Por verificar |

## El curso de la escuela (country.json: fin_ano_escolar, vacaciones_invierno, curso)

Anotado de memoria y por verificar en el calendario escolar de la Ciudad y de la Provincia de Buenos Aires:

- Calendario: las clases empiezan a fines de febrero o los primeros días de marzo (el juego usa el 1 de marzo), las vacaciones de invierno son dos semanas en julio (en la Provincia, del 21 de julio al 1 de agosto) y el año termina cerca del 19 de diciembre.
- Alumnos por curso: cerca de 28 en primaria y secundaria; con 10 el jugador tiene trato (estimación por calibrar).
- Docentes: cerca del 75 % son mujeres.
- Lo demás (cambios de docente, quiénes siguen al pasar a secundaria) se toma igual que en Chile, por calibrar.

## Notas (country.json: escala_notas, ramos, promocion)

- Escala de 1 a 10 en números enteros; en la secundaria de la Ciudad de Buenos Aires se aprueba con 6 (en la Provincia, con 7).
- En la secundaria se pasa de año con hasta dos materias previas (se rinden después); con más, se repite. En la primaria el juego no hace repetir.
- Ramos: los de los diseños curriculares de la Ciudad (Prácticas del Lenguaje en primaria; Lengua y Literatura, Historia, Geografía y las ciencias en secundaria). 9 notas por materia al año (tres por trimestre) es una estimación.

## Lo que decides tú en la pega (R6c): vacaciones, aumento y renuncia

De la [Ley de Contrato de Trabajo 20.744 (InfoLEG)](https://servicios.infoleg.gob.ar/infolegInternet/anexos/25000-29999/25552/texact.htm):

- Vacaciones (art. 150): días corridos según la antigüedad: 14 si no pasa de 5 años, 21 si pasa de 5 y no de 10, 28 si pasa de 10 y no de 20, y 35 si pasa de 20. El juego cuenta los años cumplidos con el empleador (cambia de tramo al cumplir 5, 10 y 20, unos meses antes que la ley).
- Se ganan mes a mes en el juego; la ley pide haber trabajado la mitad de los días hábiles del año (si no, un día por cada 20 trabajados, art. 153), que el juego todavía no cuenta.
- No se acumulan ni se cambian por plata mientras dura el contrato (art. 162): en el juego se juntan como máximo las de un año.
- Pago (art. 155): el día de vacaciones vale el sueldo mensual dividido por 25. Al terminar el contrato se pagan las no gozadas, proporcionales al tiempo trabajado (art. 156).
- Renuncia (art. 240): por telegrama o carta documento, gratis para el trabajador. Preaviso del trabajador (art. 231): 15 días. Si no lo da, debe al empleador la indemnización sustitutiva de esos días (art. 232), que se descuenta de lo que le pagan; el juego lo cobra como medio sueldo.
- Pedir aumento: misma base que Chile (encuesta "Raise Anatomy" de PayScale, 2018: 39 % todo, 31 % menos, 30 % nada).

## Futuros juntos (R6d): recomendar y vivir juntos

- Recomendar en tu laburo: misma probabilidad que una entrevista por contacto en `busqueda_trabajo` (35 % + 20 %).
- Subalquilar: el Código Civil y Comercial (art. 1213) no permite al locatario ceder ni sublocar sin el consentimiento del locador.
- Que a quien vive con vos no le alcance para el alquiler: el juego usa 9 % al año, la misma estimación que en Chile; la desocupación del INDEC ronda el 7 % (2024).

## Ser socios (R6d2): negocios chicos

- No hay todavía una encuesta argentina cargada: el juego usa las mismas proporciones de Chile (ganancia en salarios mínimos de la EME del INE y cierre de empresas nuevas de Chile). Por reemplazar con datos del INDEC o del Ministerio de Economía (dinámica empresarial).
- Formal: la Sociedad por Acciones Simplificada (SAS, Ley 27.349) se inscribe y después se da de alta en ARCA (ex AFIP).

## El mapa de tu barrio (D5c2)

| Dato | Fuente | Uso |
|---|---|---|
| Entrada general 2D de cine en julio de 2026: entre $15.000 y $20.000 según el complejo (Fiesta del Cine: desde $4.000) | [Perfil](https://perfil.com/noticias/sociedad/vacaciones-de-invierno-estos-son-los-precios-para-ir-al-cine-en-julio-2026.phtml), [Canal 26](https://www.canal26.com/espectaculos/2026/02/18/fiesta-del-cine-2026-vuelve-la-semana-mas-esperada-con-entradas-a-4000/) | `accion.barrio.mall.cine` 16.000 |
| El fútbol 5: canchas de pasto sintético que se alquilan por hora y se pagan entre los diez jugadores | Conocimiento general | `lugar.argentina.cancha_futbol5`; la parte de cada uno, $6.000 (estimado) |

Estimaciones por revisar: patio de comidas $15.000, pase diario de gimnasio $8.000, café $6.000, un picnic $8.000 y tomar algo en un bar $18.000 por persona.

## Caras de la gente (country.json: rostros, B8)

Cuántas personas de cada cien tienen cada tono de piel (seis, de muy claro a muy oscuro), color de ojos (café oscuro, café claro, verdes, azules) y color de pelo (negro, castaño oscuro, castaño, rubio, colorín). Son estimaciones: no encontramos una encuesta argentina de color de ojos o de pelo. Tienen más piel clara, ojos claros y pelo claro que Chile porque en el país hay más ascendencia europea, sobre todo en Buenos Aires. Conviene revisarlas. Miopía: 250 de cada mil adultos, también estimada. Las reglas de herencia son las mismas que en Chile (ver `packs/countries/chile/SOURCES.md`).

## Dónde vives en Buenos Aires (D7a-6a)

Las 9 viviendas las eligió Isaias el 29-11-2026: clase baja (La Matanza y Florencio Varela) habitación en casa de familia, depto en monoblock y casa de ladrillo en el barrio; media (Caballito) depto de 2 ambientes, PH al fondo del pasillo y depto de 3 ambientes con portero; alta (Palermo) depto con amenities, PH reciclado con terraza y casona con jardín. Los precios son de avisos publicados (no de contratos cerrados), a precios de hoy (fines de 2026).

| Dato | Fuente | Uso |
|---|---|---|
| Población (Censo 2022): La Matanza 1.837.774, Florencio Varela 497.818, Comuna 6 (Caballito) 203.043, Comuna 14 (Palermo) 249.016 | INDEC, Censo 2022, vía [Chequeado](https://chequeado.com/el-explicador/censo-2022-como-evoluciono-la-poblacion-de-la-ciudad-y-la-provincia-de-buenos-aires/), [Infozona](https://www.infozona.com.ar/?p=267203) y [citypopulation.de](https://citypopulation.de/en/argentina/caba/admin/CABA06__comuna_6/) | `peso_nacimiento` en miles (1838, 498, 203, 249). Argentina sigue con `peso_nacimiento: 0` como país: se juega eligiéndola |
| Alquiler de un depto de 2 ambientes (50 m²) en octubre de 2026: CABA $909.058, Palermo $1.019.306; 3 ambientes (70 m²) en CABA $1.230.282 | [Zonaprop Index CABA, octubre de 2026](https://www.zonaprop.com.ar/blog/wp-content/uploads/2026/11/INDEX_CABA_REPORTE_2026-10.pdf) | Palermo: `vivienda.departamento` |
| 2 ambientes en Caballito $902.907 (octubre de 2026); 3 ambientes en Caballito $1.170.965 y en Palermo $1.392.772 (Zonaprop, octubre de 2026) | [La Nación, 08-10-2026](https://www.lanacion.com.ar/propiedades/casas-y-departamentos/ni-belgrano-ni-palermo-ni-recoleta-los-barrios-con-las-propiedades-mas-buscadas-tanto-para-alquilar-nid08102026/) y [Examedia](https://examedia.com.ar/portada/post/88182878), que citan a Zonaprop | `vivienda.dos_ambientes` y `vivienda.departamento` en Caballito, `vivienda.tres_ambientes_portero` en Caballito, `vivienda.depto_amenities` en Palermo (3 ambientes; los edificios con amenities pagan más expensas, ver abajo) |
| PH de 3 ambientes en Caballito: sin reciclar $560.000 a $700.000, reciclados $680.000 a $850.000 (abril de 2026) | [Roomix, alquilar en Caballito](https://roomix.ai/blog/alquilar-en-caballito-guia-completa) | `vivienda.ph` y `vivienda.casa` en Caballito: $700.000. **Por verificar**: guía de un portal, de abril |
| PH de 3 ambientes en Palermo: avisos de $1.600.000 a $1.800.000 (PH con patio y terraza en Palermo Hollywood, $1.700.000) | Avisos de Zonaprop, noviembre de 2026 | `vivienda.ph_reciclado` y `vivienda.casa` en Palermo: $1.700.000 |
| Casas en Palermo Chico: $15.100.000 al mes | [Índice Roomix, Palermo Chico, julio de 2026](https://roomix.ai/roomix-index/palermo-chico) | `vivienda.casona`. **Por verificar**: el índice tenía solo 2 casas publicadas |
| La Matanza: alquiler típico de un depto $550.000, la mitad de la oferta entre $450.000 y $650.000 (octubre de 2026). Casas de 3 ambientes: $700.000 (Aldo Bonzi, 112 m²) y $900.000 (Ciudad Evita, 120 m²) | [Mudafy, La Matanza](https://mudafy.com.ar/alquiler/departamentos/provincia-de-buenos-aires-gba-oeste-la-matanza-san-justo/2-ambientes); avisos de Zonaprop y Mercado Libre | `vivienda.departamento` $550.000, `vivienda.depto_monoblock` $450.000 (el piso del rango), `vivienda.casa` y `vivienda.casa_de_barrio` $800.000 (entre los dos avisos) |
| Florencio Varela: precio promedio de los avisos, 2 ambientes $500.000 y 3 ambientes $700.000; 2 ambientes con $50.000 de expensas | [Zonaprop, deptos en Florencio Varela](https://www.zonaprop.com.ar/departamentos-alquiler-florencio-varela-2-ambientes.html) y [Argenprop](https://www.argenprop.com/departamentos/alquiler/florencio-varela-florencio-varela) | `vivienda.departamento` y `vivienda.depto_monoblock` $500.000, `vivienda.casa` y `vivienda.casa_de_barrio` $700.000; expensas del monoblock $50.000 (también en La Matanza) |
| Habitación: no se encontró un precio publicado. Monoambientes en San Justo de $360.000 a $460.000 (abril de 2026) | [Roomix, alquileres en San Justo](https://www.roomix.ai/blog/alquileres-san-justo-guia-2026) | `vivienda.habitacion_en_casa` y `vivienda.pieza`: **estimados** por debajo del monoambiente más barato ($300.000 en La Matanza y Caballito, $280.000 en Florencio Varela, $350.000 en Palermo) |
| Expensas en CABA: promedio $309.625 (agosto de 2026); edificios sin amenities $213.240; con amenities 21,9 % más por m² | [Canal 26, 06-09-2026](https://www.canal26.com/economia/2026/09/06/expensas-en-caba-por-las-nubes-se-registro-un-aumento-del-48-en-agosto-2026/), Octavo Piso y Propio citados por [iProfesional](https://www.iprofesional.com/actualidad/454148-expensas-en-caba-cuanto-se-paga-por-m2-en-cada-barrio-y-cuanto-encarecen-los-amenities) | `gastos_comunes`: 2 ambientes $213.240, 3 ambientes con portero $309.625, depto con amenities $377.433 ($309.625 × 1,219). El PH no paga expensas |
| Delitos cada 100 mil habitantes: La Matanza 2.093 y Florencio Varela 2.205 (2025, SNIC) | [Perfil, el mapa del delito en el conurbano](https://noticias.perfil.com/noticias/informacion-general/el-mapa-del-delito-en-el-conurbano-quienes-mejoran-y-quienes-no.phtml) | `ficha.denuncias_100mil` |
| Caballito (Comuna 6): 2.646 delitos cada 100 mil (2023). Palermo: 11.736 delitos en 2024, que con 249.016 habitantes son 4.713 cada 100 mil | Mapa del Delito de la Ciudad, vía [Mercado Libre](https://www.mercadolibre.com.ar/blog/re-zonas-cuales-son-los-barrios-mas-seguros-de-caba) y [El Auditor](https://elauditor.info/actualidad/los-puntos-seguros-de-la-ciudad-de-buenos-aires-no-se-distribuyen-segun-la-cantidad-de-delitos_a688cd266f92f600a747a187e) | `ficha.denuncias_100mil`. Ojo: la Ciudad y el SNIC cuentan distinto, y Palermo recibe mucha gente de paso. Faltan escuelas y centros de salud por barrio: no se encontró una cuenta publicada (la ficha no los muestra) |
| Ingreso total familiar medio por decil de hogares (31 aglomerados, segundo trimestre de 2026): $383.378, $717.895, $936.647, $1.179.110, $1.436.648, $1.719.387, $2.057.456, $2.582.317, $3.316.617 y $6.057.098 | [INDEC, Evolución de la distribución del ingreso (EPH), 2° trimestre de 2026](https://www.indec.gob.ar/uploads/informesdeprensa/ingresos2trim26B36ABAB2C6.pdf), cuadro 7 | `ingreso_hogar_deciles` (lo que gana el hogar de tu garante) |
| Ingreso mediano de la ocupación principal: $900.000 (segundo trimestre de 2026) | Mismo informe del INDEC, cuadro 5.1 | `ingreso_ocupado_mediano` |
| El 27,8 % de los deudores tiene al menos una deuda impaga en situación 3, 4 o 5 (junio de 2026) | Análisis de la Central de Deudores del BCRA citado por [El Economista](https://eleconomista.com.ar/finanzas/el-informe-habla-todo-mundo-analizo-20-millones-deudores-revela-verdad-sobre-mora-argentina-n97645/amp) | `morosidad` 0,278: así de seguido está en el Veraz quien responde tu aviso de "busco compañero de depto". Es parte de los deudores, no de todos los adultos (en Chile es de los adultos) |
| Para alquilar piden DNI, ingresos que tripliquen el alquiler y una garantía (propietaria, seguro de caución o fianza); depósito de un mes | [Mercado Libre, requisitos para alquilar](https://www.mercadolibre.com.ar/blog/re-requisitos-alquiler-departamentos) y [Roomix](https://roomix.ai/blog/requisitos-para-alquilar-argentina-2026) | `renta_veces` 3, `garantia_meses` 1, `meses_adelantado` 1. La garantía propietaria es el "aval" del juego (un familiar). **Del juego**: `meses_trabajo` 3 (recibos de sueldo), `renta_veces_dueno` 2, `avisos_corredora` 0,6. Falta el seguro de caución como otra salida |
| Comisión de la inmobiliaria: en la Ciudad la paga el dueño, no el inquilino (Ley 5859, tope 4,15 % del contrato); en la Provincia no hay tope y la paga el inquilino | [Ley 5859 de la Ciudad](https://boletinoficial.buenosaires.gob.ar/normativaba/norma/377206); [Diario Judicial](https://www.diariojudicial.com/news-83207-y-ahora-quien-paga-la-comision) y [hacecuentas](https://hacecuentas.com/calculadora-comision-inmobiliaria-alquiler-caba-pba) para la Provincia | `comision_corredora` 0 en Caballito y Palermo; 1 mes en La Matanza y Florencio Varela (**por verificar**: práctica habitual, sin tope legal), más IVA de 21 % (`impuesto_comision`) |
| Tiempo de viaje al trabajo: en el Gran Buenos Aires, 1 hora 35 minutos al día ida y vuelta, el más alto del país | [iProfesional](https://www.iprofesional.com/actualidad/373124-este-el-tiempo-que-invierten-en-viajar-al-trabajo-los-argentinos) (dato de 2022) | `traslado_minutos` **estimados** según lo lejos que está cada lugar del centro: La Matanza 70 (colectivo y subte), Florencio Varela 80 (tren Roca y subte), Caballito 30 (subte A), Palermo 25 (subte D). `tardes_traslado` 2, 2, 1 y 0, como en Santiago |
| Nivel del hogar por lugar | **Estimado**, igual que en Santiago: Florencio Varela 5 a 50, La Matanza 10 a 60, Caballito 35 a 85, Palermo 60 a 100 | `nivel_hogar_min` y `nivel_hogar_max` |
| La casa de la familia según el nivel: La Matanza monoblock hasta 20 y casa de ladrillo después; Florencio Varela monoblock hasta 15 y casa de ladrillo; Caballito 2 ambientes hasta 50, PH hasta 70 y 3 ambientes con portero; Palermo depto con amenities hasta 80, PH reciclado hasta 92 y casona | **Del juego** (en el conurbano viven sobre todo en casas) | `casa_familia` |

## La calle de cada lugar (D7a-6c)

- Colores del subte: línea A celeste y línea D verde (Turismo de la Ciudad, "El arte en el mundo subterráneo": https://turismo.buenosaires.gob.ar/es/article/el-arte-en-el-mundo-subterr%C3%A1neo). Cada entrada muestra el color y la letra de sus líneas (Emova, Guía del usuario 2026: https://emova.com.ar/wp-content/uploads/2026/04/Guia-del-usuario-2026-a.pdf).
- Florencio Varela está en el ramal Constitución–Bosques por Temperley del Roca (Trenes Argentinos: https://www.argentina.gob.ar/sites/default/files/ramal_constitucion_-_bosques_t.pdf), que es eléctrico (Wikipedia, Roca Line: https://en.wikipedia.org/wiki/Roca_Line). Por eso la estación lleva catenaria y andén elevado. **Estimado:** la forma de la estación (boletería de ladrillo, refugio de chapa) es la típica del Roca, no una foto de esa estación.
- **Estimado:** qué va en cada calle (kiosco, almacén, plaza, subte, estación, ciclovía en Palermo) lo elegimos por lo típico de cada lugar; no sale de un registro.

## El banco y tu cuenta (D7b-1d-1, `economia.bancos`)

Los tres bancos son nombres propios del juego que eligió Isaias el 01-12-2026: Banco de la Patria (se inspira en un banco del Estado nacional), Banco Porteño (en el banco de la Ciudad) y Banco del Plata (en un banco privado grande), sin copiar a ninguno. Montos en dinero de los paquetes (suben con la inflación del juego). Revisado el 02-12-2026.

| Dato | Fuente | Valor en el juego |
|---|---|---|
| La caja de ahorro en pesos con tarjeta de débito es gratis (apertura y mantenimiento); la cuenta gratuita universal se abre con el DNI, desde los 18 (capacidad para contratar) | BCRA, Comunicación "A" 5127 y "A" 6876; [Argentina.gob.ar, cuenta gratuita universal](https://www.argentina.gob.ar/justicia/derechofacil/leysimple/cuenta-gratuita-universal) | `banco.argentina.patria` y `banco.argentina.porteno`: caja de ahorro, mantenimiento 0, sin requisitos. `edad_minima` 18 |
| La cuenta sueldo es una caja de ahorro gratis; el trabajador elige el banco, sin pasar por el empleador | BCRA, Comunicación "A" 6042 (2016); [BCRA, #SaberEsCentral cuentas sueldo](https://www.bcra.gob.ar/noticias/saberescentral-conoce-todo-sobre-la-apertura-de-cuentas-sueldo/) | `evento.argentina.banco.cuenta_sueldo`: al entrar a un laburo en blanco elegís el banco o te la abre la empresa. **Del juego**: que la empresa pague en el Banco de la Patria |
| Mantenimiento de una cuenta corriente de banco privado: $28.435 en mayo y $31.278,50 en junio de 2026 (Macro) | Cartelera de comisiones de Banco Macro, junio de 2026 | `banco.argentina.plata`: $31.000 al mes |
| El descubierto viene con la cuenta corriente y pide calificación crediticia; acuerdo en cuenta corriente con TNA de 50 % a 61 % y más en exceso (Banco Provincia y Banco de La Pampa, 2026) | [Banco Provincia, descubierto](https://www.bancoprovincia.com.ar/CDN/Get/Descubierto_Cuenta_Corriente); [BBVA, cuenta corriente](https://www.bbva.com.ar/personas/productos/cuentas/corriente.html) | Solo el Banco del Plata lo trae. **Del juego**: acuerdo de un sueldo líquido (`linea_veces_sueldo` 1). El interés es el que ya tenía `deuda.argentina.descubierto` (90 % al año) |
| Renta para un paquete Gold: haberes de $1.100.000 (Galicia, octubre de 2024, a precios de los sueldos del paquete, que son de fines de 2024) | [Galicia, condiciones de bonificación](https://galicia.ar/content/dam/galicia/banco-galicia/personas/comisiones-minoristas/condiciones-bonificacion-081024.pdf) | `renta_minima` del Banco del Plata y de la tarjeta Gold: $1.100.000; Platinum: $2.500.000 (Eminent Platinum en la misma tabla). Pide recibo de sueldo (`pide_contrato`) |
| Tarjeta Internacional: no encontré una renta publicada. En la cuenta de casas particulares del Banco Nación el límite inicial es un salario mínimo | [Banco Nación, casas particulares](https://bna.com.ar/Personas/CasasParticulares) | **Estimado**: renta mínima de un salario mínimo ($271.571) y cupo de 1 sueldo. Gold 2 sueldos y Platinum 2,5 (del juego, como en Chile). Puntaje mínimo 600 |
| Préstamos personales: Nación hasta $50 millones (mayo de 2026) y hasta 72 cuotas; Galicia hasta $30,4 millones; TNA desde 61 % (con sueldo en el banco) a 71 % (sin sueldo ahí) | [Infobae, 27-05-2026](https://www.infobae.com/economia/2026/05/27/prestamos-personales-por-hasta-100-millones-quienes-pueden-pedir-los-creditos-de-libre-destino-de-los-principales-bancos/); [iProfesional](https://www.iprofesional.com/finanzas/466245-que-bancos-que-cobran-menos-intereses-en-prestamos-personales) | `consumo`: tope Patria $50.000.000 y Plata $30.000.000; plazos de 12 a 72 cuotas; interés el de `deuda.argentina.prestamo` (60 %). **Estimado**: tope del Porteño $20.000.000 |
| Pagar antes un préstamo personal: sin costo si se paga entero y ya pasó la cuarta parte del plazo o 180 días, lo que llegue más tarde; antes de eso, o si es una parte, cada banco cobra su comisión (Macro 3 % más IVA, Hipotecario 5 % más IVA) | Com. A 7199 del BCRA, en el [resumen del Banco Hipotecario](https://www.hipotecario.com.ar/media/f2002-prestamos-personales-resumen-clausulas-com-a-7199-052026-vf2.pdf), y [Banco Macro](https://www.macro.com.ar/documento/1580934531972), revisados el 2026-12-27 | `prepago`: `comision` 0,0363 (la de Macro), `gratis_desde_parte` 0,25 y `gratis_desde_meses` 6 |
| Antigüedad para préstamos y tarjetas: 3 meses con el sueldo en el banco (1 año sin él) | [BBVA, Mastercard Black](https://bbva.com.ar/personas/productos/tarjetas/credito/mastercard-black.html) | `meses_trabajo_minimo` 3 (en el juego, el sueldo se cobra en tu cuenta) |
| Cuánto del sueldo puede irse en cuotas: no encontré un tope publicado para préstamos personales (para el crédito UVA es 25 %) | — | **Estimado**: 30 % (`maximo_cuotas_sueldo`) |
| Veraz (Equifax) da un puntaje de 1 a 999; la Central de Deudores del BCRA pone situación 1 a 5 por días de atraso (2 desde los 31 días) | [BCRA, Central de Deudores](https://www.bcra.gob.ar/conocer-que-es-la-central-de-deudores/); [Rankia, score Veraz](https://www.rankia.com.ar/blog/creditos-prestamos-personales-argentina/4280589-que-score-veraz) | `puntaje.registro.argentina`: "Veraz". Tramos y puntos **del juego**, los mismos de Chile |
| Plazo fijo tradicional a 30 días: TNA 25-26 % en Nación a comienzos de 2026 y 19-21 % en agosto; inflación de 33,1 % en 12 meses a octubre de 2026 | [Ámbito, 26-02-2026](https://www.ambito.com/economia/plazo-fijo-y-bajas-tasas-asi-operan-los-bancos-hoy-jueves-26-febrero-n6249732); [Infobae, 07-08-2026](https://www.infobae.com/economia/2026/08/07/cuentas-remuneradas-cuales-son-las-billeteras-y-bancos-que-mas-rendimiento-ofrecen-a-sus-clientes/); [Forbes Argentina, inflación de octubre](https://www.forbesargentina.com/money/subio-inflacion-octubre-ubico-22-n102387) | `ahorro.argentina.plazo_fijo`: inflación − 7 % al año (entre −1,5 % y −9 % según el mes), plazos de 30, 90 y 365 días |
| Plazo fijo UVA: sigue a la inflación y suma 1,5 % al año desde 90 días (Nación, 2026) | [iProfesional, 23-07-2026](https://www.iprofesional.com/finanzas/451559-banco-lanza-plazo-fijo-inedito-sigue-a-la-inflacion-y-permite-retirar-intereses-cada-mes) | `ahorro.argentina.plazo_fijo_uva`: inflación + 1,5 %, plazos de 90, 180 y 365 días. Es donde va la meta del anticipo |
| Fondos money market: TNA de 18,5 % a 19 % (agosto de 2026), rescate en el día | [iProfesional, fondos vs plazo fijo](https://www.iprofesional.com/finanzas/462626-fondos-comunes-versus-plazo-fijo-donde-conviene-mas-invertir) | `ahorro.argentina.money_market`: inflación − 8 %. **Estimado**: se mueve poco (1 punto) y no le pega una crisis |
| La caja de ahorro en pesos no paga interés | BCRA, Comunicación "A" 5127 (caja de ahorro gratuita); práctica bancaria | `ahorro.argentina.caja`: `tasa_nominal` 0 (pierde lo que sube la inflación) |
| Anticipo para comprar: el crédito UVA financia hasta el 75 %; un 2 ambientes de 50 m² en La Matanza a US$ 1.500 el m² son US$ 75.000, y el 25 % son US$ 18.750 a $1.495 por dólar | Datos del boceto de Mudate (UdeSA y Mercado Libre, marzo de 2026; dólar oficial de junio de 2026, **por verificar**) | `meta.pie_casa`: $28.000.000 |
| Sin descubierto, las cuentas de luz, agua y gas que no se pagan cobran interés por mora | Práctica de las empresas de servicios; no encontré una tasa común | **Estimado**: `recargo_atraso` 3 % al mes, como en Chile |

Simplificaciones: no hay cuenta en dólares hasta que llegue el dólar del juego (1d-2); no se cobra el IVA sobre los intereses del préstamo; la meta de viaje de Chile no tiene todavía su versión argentina con precios.

## Licencias médicas (D8-2d, 2026-12-03, `salud/licencias.json`)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Por una enfermedad o un accidente que no es del trabajo ("inculpable"), el empleador sigue pagando la remuneración: 3 meses con menos de 5 años de antigüedad y 6 meses con 5 o más; con cargas de familia, 6 y 12 | Ley de Contrato de Trabajo 20.744, art. 208 | `paga_empleador: true`, `meses_pagados: 3`, `meses_pagados_antiguedad: 6`, `anios_antiguedad: 5`, `por_cargas_de_familia: 2` |
| El trabajador avisa y presenta el certificado; el empleador puede mandar un médico de control. No hay una entidad que autorice o rechace la licencia | LCT, arts. 209 y 210 | Queda aceptada al tiro; no hay rechazo ni reclamo |
| Terminados los meses pagos, el empleador guarda el puesto un año más, sin sueldo | LCT, art. 211 | La liquidación deja de pagar los días con licencia; el texto del expediente lo dice |
| Accidente del trabajo o in itinere: la ART da la atención médica gratis y la prestación por incapacidad laboral temporaria, igual a la remuneración; los primeros 10 días los paga el empleador y desde el día 11 la ART | Ley 24.557 de Riesgos del Trabajo, arts. 6 y 13 | `jugador.dar_licencia_mutual`: el sueldo sigue completo todo lo que dure; paga `pagador.art` |
| Accidentes de trabajo y enfermedades profesionales con baja: 37,6 por cada mil trabajadores cubiertos (2024) | SRT, Informe anual de accidentabilidad laboral 2024 (resumen ejecutivo e infográfico) | `evento.argentina.accidente.trabajo`: `probabilidad_anual: 0.0376` |
| Accidentes in itinere: 13,0 por cada mil trabajadores cubiertos (2024) | SRT, Informe anual de accidentabilidad laboral 2024 | `evento.argentina.accidente.in_itinere`: `probabilidad_anual: 0.013` |
| El monotributista y quien trabaja sin registrar no tienen licencia paga ni ART | LCT (solo relación de dependencia); Ley 24.557 | `cubre_honorarios: false`; informal sin pago |

Estimaciones por revisar:
- Los días de baja por accidente (32): el informe infográfico de la SRT muestra "Días de baja: 32,0", pero no pude abrir el documento (la página de la SRT está bloqueada desde acá) para confirmar a qué grupo corresponde. Se usa para los dos accidentes.
- Las dos tasas de la SRT salen de los resultados de un buscador, no del PDF abierto: hay que confirmarlas en el resumen ejecutivo 2024.
- Simplificaciones: los meses pagos cuentan por cada licencia (la ley los cuenta por cada enfermedad, y las recaídas dentro de 2 años se suman); "cargas de familia" es tener cónyuge o hijos menores; si la licencia pasa de los meses pagos, el mes entero con licencia queda sin sueldo; el juego no distingue los 10 días del empleador de los de la ART porque al trabajador le llega igual.
- Falta: el choque de tránsito en Argentina (no encontré el total nacional de lesionados de la ANSV, solo los fallecidos), y la reforma laboral en discusión en 2026, que podría cambiar el art. 208.

## Comprar casa: Mudate (D7b-1d-2, `economia.vivienda.comprar` y `ventas` de cada barrio)

Bocetos aprobados por Isaias el 01-12-2026: precios en dólares, el dólar del juego sube con la inflación del juego (como la UF en Chile) y Florencio Varela sin casas en venta hasta tener un precio con fuente. Revisado el 03-12-2026.

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Departamentos en venta, precio medio por m² en octubre de 2026: Palermo US$ 3.475, Caballito US$ 2.442 (CABA US$ 2.493). Casas: Palermo US$ 3.368, CABA US$ 1.815 | [Zonaprop, Index CABA de octubre de 2026](https://www.zonaprop.com.ar/blog/wp-content/uploads/2026/11/INDEX_CABA_REPORTE_2026-10.pdf) | Caballito: 2 ambientes (50 m²) US$ 122.000 y 3 ambientes con portero (70 m²) US$ 171.000. Palermo: depto con amenities (75 m²) US$ 261.000; PH reciclado (110 m²) US$ 370.000 y casona (350 m²) US$ 1.179.000, al precio de las casas de Palermo |
| PH en Caballito: no encontré un precio por m² publicado | — | **Estimado**: el precio de los deptos de Caballito por la relación casas/deptos de CABA (1.815 / 2.493): US$ 1.778 el m², US$ 124.000 por 70 m² |
| La Matanza: US$ 1.500 por m², precio de avisos (marzo de 2026) | Mercado Libre y UdeSA, vía Puebla Inmobiliaria (ya en los bocetos) | Depto en monoblock (55 m²) US$ 82.500 y casa de barrio (70 m²) US$ 105.000. Es precio pedido, no de venta |
| Florencio Varela: solo avisos sueltos (de US$ 340 a 1.400 el m²), sin un índice | — | Sin `ventas`: no aparece en Mudate (decisión de Isaias) |
| Dólar oficial en el Banco Nación: $1.515 para la venta (21-08-2026, el último dato que encontré) | [El Cronista, 21-08-2026](https://www.cronista.com/finanzas-mercados/dolar-hoy-a-cuanto-cotiza-el-oficial-en-los-bancos-de-la-city-este-viernes-21-de-agosto/) | `valor_unidad`: 1.515. Sube con la inflación del juego. **Por verificar** el de diciembre |
| Crédito UVA del Banco Nación: hasta 75 % del valor, cuota hasta 25 % de los ingresos, de 15 a 30 años, 6,7 % + UVA con sueldo en el banco (noviembre de 2026; después subió la tasa) | Notas de La Nación, Ámbito e iProfesional de los bocetos; [iProfesional, el Nación subió la tasa](https://www.iprofesional.com/economia/462106-creditos-hipotecarios-uva-nacion-sube-tasa-interes-condiciones-bancos) | Para la cuota del aviso: `pie_minimo` 0,25, `maximo_dividendo_sueldo` 0,25, `tasa_anual` 0,067, `plazo_aviso` 20. La tasa se revisa en 1d-3 (el crédito UVA) |
| Gastos de compra: 5 % a 9 % (escribano 1 a 2 % + IVA, inmobiliaria 3 a 4 % + IVA, sellos exentos por vivienda única) | Mudafy y Zabala (2026), de los bocetos | `gastos_compra`: 7 % |
| Antigüedad en el laburo y seguros del crédito: no encontré cifras publicadas | — | **Estimado**: `meses_trabajo` 12 y `seguros_mes` 0,04 % de lo prestado, como en Chile |
| Ofrecer menos y que el dueño acepte | Las mismas estimaciones de Chile (D7b-1b) | `rebaja_oferta` 5 %, `acepta_oferta` 0,4 |

## ¿Cómo la pagás?: el crédito UVA (D7b-1d-3, `economia.vivienda.comprar.bancos`)

Los tres bancos del juego dan crédito hipotecario UVA. La tasa baja si cobrás el sueldo en ese banco (`tasa_con_sueldo`) y, en el Banco Porteño, si la propiedad queda en la Ciudad (`tasa_en_comunas`). Revisado el 03-12-2026.

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Banco Nación: 6,7 % + UVA para quien cobra el sueldo en el banco (vivienda única hasta 210.000 UVA), 12 % para el resto; hasta 30 años y 75 % del valor | [Ámbito, qué bancos bajaron más sus tasas](https://www.ambito.com/economia/creditos-hipotecarios-uva-2026-que-bancos-bajaron-mas-sus-tasas-y-cuales-son-los-mas-baratos-n6322581) y [El Cronista, cuál conviene](https://www.cronista.com/finanzas-mercados/nuevos-creditos-hipotecarios-uva-tasas-desde-65-plazos-y-requisitos-en-nacion-ciudad-provincia-bbva-galicia-macro-y-santander/) | Banco de la Patria: `tasa_anual` 0,12 y `tasa_con_sueldo` 0,067. **Por verificar**: un ranking de iProfesional de julio de 2026 daba 6 % con sueldo; usé el dato más nuevo |
| Banco Ciudad: 6,5 % + UVA para la primera vivienda en la Ciudad de Buenos Aires (bonificación hasta el 31-12-2026, tope de 80 m² y 25 años); fuera de esa línea, 7,5 % con sueldo en el banco y 9,5 % el resto | Las mismas notas y [El Cronista, créditos UVA en octubre de 2026](https://www.cronista.com/economia-politica/creditos-uva-en-octubre-de-2026-cuales-son-los-bancos-con-las-tasas-mas-bajas-y-que-proporcion-cuotaingreso-piden/) | Banco Porteño: `tasa_anual` 0,095, `tasa_con_sueldo` 0,075 y `tasa_en_comunas` 0,065 en Caballito y Palermo. El juego no aplica el tope de 80 m² ni el de 25 años de esa línea, y la deja después de 2026 (**simplificación**) |
| Bancos privados (Galicia, Santander): 7,5 % con sueldo en el banco según el comparador de El Cronista de octubre de 2026; sin sueldo, "entre 9,5 % y 11,5 %" según otras notas, que no coinciden entre sí | El Cronista (octubre de 2026) | Banco del Plata: `tasa_con_sueldo` 0,075 y `tasa_anual` 0,105. **Estimado**: 10,5 % es el medio del rango sin sueldo |
| Puntaje mínimo de cada banco para el hipotecario | — | **Estimado**: los mismos de su préstamo personal (450, 500 y 550) |
| La cuota en pesos sube con la UVA, que sigue a la inflación (CER) | Banco Central, definición de la UVA | `cuota_despues_anos` 5: la pantalla muestra la cuota del año 1 y la del año 6 si los precios siguen subiendo como en los últimos 12 meses del juego. No es una promesa: es una cuenta con la inflación que ya vivió el jugador |
| Pedir el crédito entre dos (D7b-1d-4): el Banco Nación admite hasta dos titulares y la cuota de hasta 25 % se mide con los ingresos de todos; el Banco Hipotecario suma ingresos de "pareja, conviviente o cónyuge" y acepta como prueba de convivencia la unión convivencial inscripta, un alquiler a nombre de los dos, hijos en común o facturas al mismo domicilio | [Banco Nación, créditos hipotecarios](https://bna.com.ar/Personas/CreditosHipotecarios), [Banco Hipotecario, preguntas frecuentes del crédito UVA](https://www.hipotecario.com.ar/media/preguntas-frecuentes-ph-3.11.pdf) y [El Cronista, qué bancos permiten sumar sueldos](https://www.cronista.com/economia-politica/creditos-hipotecarios-que-bancos-permiten-sumar-sueldos-para-pedir-el-prestamo) | `suma_pareja`: la pareja con la que vivís puede ser cotitular (vivir juntos es la prueba de convivencia). El banco la revisa como a vos: deudas o Veraz, trabajo en blanco y antigüedad (`meses_trabajo`). Sin mínimos de sueldo propios del cotitular: no encontré cifras |
| Que tu pareja acepte firmar | — | **Estimado (diseño del juego)**: firma si te tiene cariño desde 60 y confianza desde 50 (`carino_minimo`, `confianza_minima`); contesta en 1 semana por Mensajito y, si dice que no, podés volver a preguntar en 8 semanas |

## Los papeles de la propiedad (D7b-2b-1, `economia.vivienda.comprar.tramites`)

Revisado el 06-12-2026. Lo que no tiene fuente va marcado como **estimado**.

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Reserva o seña: se deja en la inmobiliaria al ofertar y se descuenta del precio; suele ser un monto fijo en dólares | Guías de Mudafy y Zabala (2026), de los bocetos | **Estimado**: `garantia_unidades` US$ 2.000 |
| Certificados antes de escriturar: dominio (que quien vende sea el dueño y no haya embargos) e inhibición (que pueda disponer de sus bienes); con una inhibición no se puede escriturar hasta levantarla | Colegio de Escribanos de la Ciudad de Buenos Aires, guías de compra; Mudafy | `problemas_titulos_tipos` ["inhibicion"]: no se puede seguir igual; esperar 6 a 10 semanas o dejarla y te devuelven la reserva. **Estimado**: 1 de cada 10 (`problema_titulos` 0,1) y los plazos |
| Escribano: entre 1 % y 2 % del precio + IVA (21 %) | Mudafy y Zabala (2026) | **Estimado**: el tope, 2 % + IVA = `parte_precio` 0,0242 |
| Sellos en la Ciudad: 3,5 % del precio; exenta la compra de vivienda única hasta $226,1 millones (2026) y, si la pasa, se paga solo sobre lo que excede; por costumbre lo pagan por mitades comprador y vendedor | [Colegio de Escribanos, cuadro de magnitudes 2026](https://www.colegio-escribanos.org.ar/noticias/2026_01_05_Cuadro-Magnitudes-Instituto-Derecho-Tributario.pdf) y [La Nación, la letra chica del cambio en sellos](https://www.lanacion.com.ar/propiedades/casas-y-departamentos/la-letra-chica-de-la-modificacion-del-impuesto-a-los-sellos-en-la-compraventa-de-propiedades-en-caba-nid09012025/) | `sellos`: tu mitad, 1,75 %, con `exento_hasta` 226.100.000 (sube con los precios) en Caballito y Palermo. El juego supone que es tu vivienda única (**simplificación**) |
| Sellos en la Provincia de Buenos Aires: hasta 2 %, con exención para vivienda única según la valuación fiscal; no encontré el tope vigente | Ley impositiva bonaerense 15.558 (sin cifras a la vista) | **Estimado**: `sellos_provincia` tu mitad, 1 %, sin exención, en La Matanza y Florencio Varela. **Por verificar** |
| Impuesto a la Transferencia de Inmuebles (ITI, 1,5 % del vendedor): derogado desde 2025 | Ley 27.743 | Ninguno |
| Escritura e hipoteca se firman el mismo día en la escribanía y la posesión se da ese día | Práctica de las escribanías (Colegio de Escribanos) | `semanas_inscripcion` [0] y `semanas_llaves` [0] |
| Alquiler: el inquilino puede irse cuando quiera; si se va antes de terminar, paga el 10 % de lo que falta del contrato | DNU 70/2023, art. 1221 del Código Civil y Comercial | `aviso_arriendo_meses` 0 y `multa_rescision` 0,1 |
| Crédito UVA como deuda: 6,7 % + UVA a 30 años, con seguros | Ver "¿Cómo la pagás?" arriba | `deuda.argentina.hipotecario_uva` |

## Retos al comprar (D7b-2b-2, `tramites`)

Revisado el 06-12-2026.

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Estafas con la seña o la reserva: avisos con fotos de propiedades reales y un falso dueño que pide plata para "reservar" | Defensoría del Pueblo bonaerense y [Infobae, cómo evitar estafas inmobiliarias](https://www.infobae.com/economia/2024/09/12/como-evitar-estafas-inmobiliarias-una-guia-esencial-para-comprar-una-casa-sin-riesgos/), que recomienda verificar la titularidad en el Registro de la Propiedad antes de pagar; [La Nación, una falsa reserva](https://www.lanacion.com.ar/seguridad/una-falsa-reserva-dos-jovenes-estafados-y-un-departamento-saqueado-el-caso-que-expone-una-nueva-nid05082025/) | `falso_dueno` 0,05: **estimado**, no hay estadística pública (el mismo 5 % que Isaias eligió para Chile) |
| Informe N° 1 de dominio y gravámenes del Registro de la Propiedad Inmueble de la Capital: 20 módulos (Disposición 6/2026); el valor del módulo no lo encontré. Un sitio privado lo da entre $15.000 y $30.000 (abril de 2026) | [Argentina.gob.ar, Informe N° 1](https://www.argentina.gob.ar/servicio/tramitar-informe-ndeg-1-dominio-y-gravamenes), [RPI, Disposición 6/2026](https://www.colegio-escribanos.org.ar/noticias/2026_07_22_RPI-Disp-6-26-Anexo.pdf), [Roomix](https://roomix.ai/blog/informes-dominio-inhibicion) | **Estimado**: `certificado_dominio` US$ 15 (unos $22.700) |
| Lo que la propiedad esconde (humedad tapada, ruido) | — | **Estimado**, como en Chile: humedad 20 %, ruido 15 %, arreglo de la humedad US$ 400 (`arreglo_humedad`, parecido a las UF 10 de Chile), ruido −4 de felicidad |
| Deuda de expensas: el escribano pide al administrador el certificado de deuda antes de escriturar (art. 2067 del Código Civil y Comercial) | Código Civil y Comercial | Sin el secreto "deuda_gastos_comunes" en Argentina |

## Con quién naces (`familia_al_nacer`, familias distintas parte 1, 2026-12-06)

- **ESTIMADO casi entero:** se usan las proporciones de Chile al nacer, porque las tablas oficiales (DEIS, Anuario de Estadísticas Vitales 2023: situación conyugal de la madre y orden de nacimiento) no se pudieron bajar. Referencia de la Ciudad de Buenos Aires 2022: 65 % de los niños vive con ambos padres y 29,6 % solo con la madre ([Puntal](https://www.puntal.com.ar/familia/en-8-cada-10-hogares-monoparentales-la-mujer-es-jefa-hogar-n218538)).
- **Familia (4) y residencia (5):** SENAF y UNICEF, relevamiento 2020: 9.754 niños sin cuidados parentales, 58,5 % en hogares (residencias) y 41 % con familia extensa o referentes ([UNICEF Argentina](https://www.unicef.org/argentina/informes/situaci%C3%B3n-de-ni%C3%B1os-ni%C3%B1as-y-adolescentes-sin-cuidados-parentales-en-argentina)). Son unas cinco veces menos que en Chile por niño, y así se escalaron.
- **Por revisar:** `papa_no_reconoce`, `con_abuelos` y `hermanos_mayores` vienen de Chile.

## Tus papás se separan (familia_crecer.json)

- `probabilidad_anual` 0,013: calculada para pasar de ~82 % al nacer a ~65 % con ambos papás a los 17, como en la Encuesta Anual de Hogares de CABA 2022 (65 % con ambos, 29,6 % solo con la mamá). ESTIMADO para todo el país: falta el dato nacional del INDEC.
- Con quién se queda (72 % mamá, 18 % papá, 10 % compartido): ESTIMADO, igual que en Chile; el Código Civil y Comercial (art. 650-651) prefiere el cuidado compartido, pero en la práctica la mayoría vive con la mamá.

## Tu casa: lo que vale, ABL e Inmobiliario (D7b-3a, `economia.vivienda.comprar.valor_casa` e `impuestos_casa`, 2026-12-06)

| Dato | Fuente | En el juego |
|---|---|---|
| Metro cuadrado de departamentos en CABA (Zonaprop): US$ 2.467 en junio de 2026, +1,6 % en 12 meses, 12 % bajo el máximo histórico | [Mercado, Zonaprop](https://mercado.com.ar/ladrillos-y-proyectos/zonaprop-el-m2-en-caba-llega-a-us-2-462-y-la-suba-interanual-de-venta-marca-un-minimo-en-dos-anos) | `alza_anual` 0,016 (en dólares) |
| Cuánto cambia un año de otro | — | `variacion_anual` ±0,03 y `rango` ±5 %: **estimación** |
| ABL en Caballito: avisos de 2026 dicen $14.800 (junio) y $16.570 (agosto) al mes; una guía da $8.000 a $20.000 al mes. El monto oficial depende de la valuación fiscal de cada partida (AGIP) | Avisos de alquiler en Caballito (Zonaprop, Argenprop); [Roomix](https://roomix.ai/blog/alquilar-en-caballito-para-inversores) | `impuesto.argentina.abl` en Caballito y Palermo: 0,1 % del valor al año, mes a mes (un PH de US$ 124.000 paga unos $15.600 al mes): **estimación** |
| Jubilados y pensionados con una sola vivienda, donde viven, y haber de hasta 4 mínimas: ABL exento (trámite en AGIP) | [BAE Negocios](https://www.baenegocios.com/amp/ABL-gratis-para-jubilados-en-CABA-requisitos-y-como-tramitarlo-en-2026-20251229-0011/) | `exento_jubilado`: con pensión y viviendo ahí. No revisa el tope de haber ni el de valuación (**simplificación**) |
| Impuesto Inmobiliario urbano de ARBA (La Matanza): no encontré montos ni el calendario de cuotas 2026 | — | `impuesto.argentina.inmobiliario`: 0,1 % del valor al año, mes a mes: **estimación** |

## La familia sigue cambiando (familia_crecer.json, F2b)

- Hermanos menores (`nuevo_hermano`, `hermano_papa`) 0,11 al año, con 2 años entre hermanos y la mamá hasta los 42: calibrado con el simulador para que la cantidad de hermanos menores se parezca a la de hermanos mayores (en una población estable, ser el menor es tan común como ser el mayor): ~45 % sin hermanos menores. ESTIMADO, igual que los hermanos mayores (falta la tabla de orden de nacimiento del INE).
- Pareja nueva de tu mamá o tu papá (`pareja_mama`, `pareja_papa`) 0,08 al año mientras eres menor y no están juntos: ESTIMADO. Con eso, ~1 de cada 4 vidas conoce a un padrastro o madrastra antes de los 18; un estudio de la UDD sobre familias reconstituidas en Chile da entre 18 % (quintil más rico) y 34 % (más pobre).
- Quedarse sin papás (`sin_papas`): sale solo de la mortalidad real de los papás. Con abuelos vivos, 73 % se va con su familia y 27 % a una residencia, como el cuidado alternativo de Mejor Niñez (73 % familias de acogida extensas); sin abuelos, a una residencia (los tíos todavía no existen en el juego).

## Alquilar tu casa (D7b-3b, `economia.vivienda.comprar.arrendar_casa`, 2026-12-06)

| Dato | Fuente | En el juego |
|---|---|---|
| El alquiler de tu casa sale del alquiler típico de su tipo en su barrio (la misma tabla de los avisos) | Los alquileres de cada barrio de `country.json` (fuentes en la sección de Dónde vivís de Argentina) | `precios` [−5 %, 0, +10 %] |
| Más caro, menos interesados | — | `postulantes_por_precio` [4, 3, 1]: **estimación** |
| En CABA la comisión inmobiliaria del alquiler de vivienda la paga el dueño: hasta 4,15 % del valor total del contrato; el inquilino no paga comisión (Ley 5859). Un fallo la declaró inconstitucional y está apelado ante la Corte Suprema | [Gobierno de la Ciudad, manual de inquilinos y propietarios](https://vivienda.buenosaires.gob.ar/manual-inquilinos-propietarios); [Colegio de Escribanos](https://www.colegio-escribanos.org.ar/2017/09/08/importante-ley-no-5859); [Ámbito](https://www.ambito.com/ciudad-la-justicia-declaro-inconstitucional-la-ley-alquileres-n5025618) | `comision_contrato` 0,0415 + IVA 21 % en las cuatro comunas (en Provincia, **por verificar**) |
| Desde el DNU 70/2023 el plazo se pacta libre; si no se dice, 2 años | [Defensoría bonaerense, guía para inquilinos 2024](https://www.defensorba.org.ar/pdfs/guia-practica-para-inquilinos-2024.pdf) | `plazo_meses` 24; el dueño no puede pedir la casa antes de que termine (`aviso_meses` 0) |
| La referencia del dueño anterior a veces no dice la verdad | — | `referencia_miente` 0,2: **estimación** |
| Edad de los interesados | — | `edad_postulantes` [24, 60]: **estimación** |
| Algunos postulantes piden rebaja; si les ofrecés quedarse al medio, a veces aceptan (idea 3 del rediseño, 07-12-2026) | — (en un alquiler se negocia, pero no hay estadística pública) | `pide_rebaja` 0,25, `rebaja` 0,05, `acepta_al_medio` 0,5: **estimaciones** |
| Un postulante a veces conoce a alguien de tu gente (idea 4) | — | `conocido_en_comun` 0,15: **estimación** |
| Inquilino que deja de pagar (D7b-3b-2) | — | `no_paga` 0,08, `no_paga_peso_referencia` [0,5; 1; 2,5], `no_paga_desde_meses` [2, 10]: **estimación** |
| Aviso copiado con tus fotos (idea 10): cobran el depósito antes de mostrar la casa | Estafa conocida en portales de alquiler (sin estadística pública en Argentina) | `aviso_copiado` 0,03 por aviso y `precio_copiado` 0,7: **estimaciones** (las mismas de Chile) |
| El inquilino pide dejar el ajuste en la mitad (idea 13) | — | `reajuste_pide_medio` 0,25: **estimación** |
| Paga al intimarlo por carta documento | — | `paga_al_cobrar` 0,3: **estimación** |
| Acepta pagar en cuotas | Decisión de Isaias (08-12-2026) | `acepta_cuotas` 0,5; `cuotas` 3: **estimación** |
| Abogado del juicio de desalojo | — | `abogado` $1.500.000 (precios de fines de 2024): **estimación sin fuente** |
| Intimación previa de pago (al menos 10 días corridos), mediación obligatoria y juicio de desalojo | Código Civil y Comercial art. 1222; La Nación (08-2025) | `juicio_meses` [6, 14] con la mediación: **estimación** de calculadoras de juicios (hacecuentas.com), sin dato oficial |
| Franja de lo que se alquila en tu barrio (idea 1): el alquiler típico ±5 % | El mismo rango ±5 % del valor de tu casa, aprobado por Isaias el 06-12-2026 | **estimación** (código: `LifePresenter.BandHalf`) |
| Lo que te rinde tu casa (idea 5) se compara con el plazo fijo del paquete | el plazo fijo, `tasa_real` de este archivo | Arriendo × 12 / valor de hoy |
| Ganancias por el alquiler | — | Todavía no se cobra (**simplificación**: el juego no tiene Ganancias de personas) |

## Cuota alimentaria (familia_crecer.json, F2d)

- `pension_fijada` 0,5 al año: ESTIMADO, como en Chile.
- `pension_no_llego` 0,15 al año: calibrado para que ~68 % de las vidas con cuota no la reciban o la reciban irregular, como UNICEF Argentina (julio 2024: 56 % de las madres no recibe la cuota y 68 % si se suman quienes la reciben de forma irregular; el 61 % de los casos por mala relación).
- Duración: hasta los 21, o 25 si estudia (Código Civil y Comercial, arts. 658 y 663). Registro de Deudores Alimentarios Morosos (CABA, Ley 269): no se puede sacar el registro de conducir ni abrir cuentas.

## P4b: dónde se nace (Al azar con la probabilidad real de nacer ahí, 06-12-2026)

| Dato | Fuente | Uso |
|---|---|---|
| Nacimientos 2023 por comuna de residencia de la madre, Ciudad de Buenos Aires: Comuna 6 (Caballito) 1.108, Comuna 14 (Palermo) 2.578 (total de la Ciudad 23.760) | Instituto de Estadística y Censos de la Ciudad, [Anuario Estadístico 2024](https://www.estadisticaciudad.gob.ar/eyc/wp-content/uploads/2025/06/anuario_estadistico_2024.pdf), cuadro 3.C.2 | `peso_nacimiento` de Caballito y Palermo |
| Nacimientos 2023 en La Matanza: 15.905 (22.513 en 2019) | Observatorio de Datos Estratégicos de la Provincia de Buenos Aires, citado por la prensa ([El Eco](https://www.eleco.com.ar/provincia/la-provincia-de-buenos-aires-registra-una-caida-historica-en-la-cantidad-de-nacimientos), [DIB](https://dib.com.ar/sociedad/la-provincia-buenos-aires-perdio-casi-tres-cada-diez-nacimientos-apenas-cuatro-anos-n55154)) | `peso_nacimiento` de La Matanza. Confirmar en el dataset "Nacidos vivos" del Ministerio de Salud bonaerense (catalogo.datos.gba.gob.ar), bloqueado desde la nube |
| Florencio Varela: 4.613 | **ESTIMADO**: tasa de la provincia en 2023 (162.380 nacidos vivos / 17.523.996 habitantes del Censo 2022 = 9,27 por mil) × 497.818 habitantes del partido (Censo 2022) | `peso_nacimiento` de Florencio Varela. Reemplazar por el dato del partido en el dataset bonaerense |
| Nacidos vivos en Argentina 2022: 495.295 | DEIS, Ministerio de Salud de la Nación, [Anuario de Estadísticas Vitales](https://argentina.gob.ar/sites/default/files/serie_5_nro_67_anuario_vitales_2023-version_final.pdf) (serie 5) | Referencia: con la proporción real, 3 de cada 4 vidas nacerían en Argentina. Isaias eligió el 06-12-2026 mitad y mitad entre Chile y Argentina (`al_azar_del_jugador`), con datos reales dentro de cada país. `peso_nacimiento: 0` del país sigue solo para las partidas sin país (pruebas y simulador, calibrados con Chile) |
## Hermanastros (familia_al_nacer: pareja_con_hijos, hijos_de_la_pareja; F2e)

- `pareja_con_hijos` 0,5 y `hijos_de_la_pareja` [65, 35] (uno o dos): ESTIMADO. A los 30-45 años la mayoría de los adultos ya tiene hijos, y quienes rehacen su vida después de separarse suelen traerlos; falta un dato oficial de cuántas familias reconstituidas tienen hijos de los dos lados. Los hijos los tuvo entre los 20 y los 35 años.

## Vender tu casa (D7b-3c, `economia.vivienda.comprar.vender_casa`, 2026-12-10)

| Dato | Fuente | En el juego |
|---|---|---|
| Las casas se venden en dólares; el precio sale de lo que vale tu casa hoy (D7b-3a) | Práctica del mercado de CABA | `precios` [−5 %, 0, +5 %]; se muestra en US$ con los pesos al lado |
| Tiempo en el mercado y ofertas | Igual que Chile (sin dato propio de CABA) | `meses_ofertas` [2, 3, 5], `meses_sin_corredor` 1, `ofertas_por_precio` [3, 2, 1], `visitas_por_precio` [8, 5, 2]: **estimación** |
| Ofertas por debajo y venta que se cae | Igual que Chile | `ofrece_menos` 0,5, `rebaja` [0,03; 0,08], `acepta_al_medio` 0,5, `preaprobado` 0,5, `se_cae` 0,2, `se_cae_preaprobado` 0,1: **estimación aprobada por Isaias (10-12-2026)** |
| Reserva, boleto con seña y escritura con escribano (entrega el mismo día) | Mudafy, iProfesional (2026) | `pasos` reserva 1 mes, boleto 1 mes, escritura 1 mes: **estimación** |
| Seña: si quien compra se arrepiente la pierde; si quien vende se arrepiente la devuelve doble | Código Civil y Comercial art. 1059 | `multa` 0,1 del precio (la seña), `sena_adelantada` true: **estimación** del monto (cada boleto fija la suya) |
| Inmobiliaria: ~3 % + IVA a quien vende | Mudafy, Hacecuentas (2026) | `comision` 0,03, `impuesto_comision` 0,21 |
| Impuesto de Sellos CABA: 2,7 % (o 3,5 % sobre el tope), mitad cada parte; certificados ~0,2 % | Ámbito, iProfesional (2026) | `gastos_vendedor`: sellos 0,0135, certificados 0,002 (no se aplica la exención de vivienda única: **simplificación**) |
| Impuesto a la ganancia de quien vende | ITI derogado para inmuebles comprados desde 2018 (Ley 27.430); el cedular del 15 % **por verificar** | El juego no cobra impuesto a la ganancia |
| Te ofrecen comprar tu casa sin publicarla (idea 9) y sugerir bajar el precio (idea 4) | — | `oferta_sin_publicar` 0,03 al año, `precio_sin_publicar` [−8 %, +2 %], `sugiere_bajar_meses` 2: **estimación** |


## Tiempo libre (12-12-2026)

- **La jornada.** Ley 11.544: jornada legal de 48 horas semanales (más que en Chile). **Estimación:** el laburo se lleva 9 tiempos libres al mes (8 en Chile).
- **Ayuda en la casa.** Personal de casas particulares (Ley 26.844), categoría tareas generales: junio de 2026, $3.600,66 la hora con retiro y $441.729,02 al mes (Comisión Nacional de Trabajo en Casas Particulares, informado por El Economista y C5N). **Estimación:** un día a la semana (8 horas, unas 35 horas al mes) ≈ $124.700 + aportes ≈ $130.000; media jornada (20 horas a la semana, unas 87 al mes) ≈ $312.000 + aportes ≈ $320.000.
- **Súper a domicilio.** **Estimación:** dos compras al mes con envío de unos $4.000 = $8.000.
- El resto (base 16, tope 12, causas) es igual que en Chile: ver `packs/countries/chile/SOURCES.md`.

## MiTubo, ver videos (parte 1, 2026-12-11, `mitubo` en `economia` de country.json)

Montos para apoyar a un creador: $1.200, $2.500 y $6.000 pesos argentinos de hoy (**estimación**, se reajustan con los precios). Las demás reglas son las de Chile (ver `packs/countries/chile/SOURCES.md`).

## Vitrina parte 3: control parental y dejar las redes (16-12-2026)

- `ley.edad_consentimiento_datos` = 13: Argentina no tiene una edad de consentimiento para datos en la Ley 25.326; se usa la de Google para manejar tu propia cuenta, 13 años (support.google.com/accounts/answer/1350409). Antes de esa edad, el control parental (Family Link) puede pedir permiso para cada descarga.
- Qué mamás y papás activan "pedir permiso para descargar" y cuándo dicen que sí: **estimación** (igual que en Chile).
- `tiempo.sin_redes`: Allcott y otros (2020), American Economic Review 110(3): 629-676 (ver el SOURCES.md de Chile).

- App falsa del banco en Vitrina (`app.banco_falso`, `probabilidad_anual` 0,12) y permisos de Instante (`probabilidad_por` 0,6 en la casa sola): **estimaciones**, las mismas que en Chile (ver el SOURCES.md de Chile). En Argentina el banco pide DNI y clave.

## Si dejás de pagar tu casa: cuota UVA, ejecución y subasta (D7b-3d-4, `economia.vivienda.comprar.remate_casa`, 2026-12-27)

Las páginas de argentina.gob.ar, El Cronista e iProfesional no abren desde donde se programa: lo que sale de ellas se leyó en el resumen del buscador y queda **por verificar** en la página misma.

| Dato | Fuente | En el juego |
|---|---|---|
| La cuota UVA sube con la inflación y el banco la da cuando es hasta el 25 % de tus ingresos | Banco Nación, créditos hipotecarios (la misma de `maximo_dividendo_sueldo`) | `mide_sueldo`: la pantalla muestra qué parte de lo que ganás se lleva hoy, al lado del 25 % |
| Con unos 60 días de mora el acreedor intima por medio fehaciente (carta documento) | Ley 24.441, art. 53 | `meses_cobranza` 2. La firma el estudio de abogados del banco |
| Con 3 cuotas seguidas sin pagar (o 6 alternadas) el banco puede dar por vencidos los plazos y reclamar toda la deuda | Banco Nación, modelo de contrato de préstamos hipotecarios UVA (ModeloDeCttoCreditoYMinutaHipotecaria_PrestamosUVA.pdf) | `cobra_todo` true. `meses_demanda` 4: 3 cuotas de contrato y 1 mes para presentar la demanda (**estimación**) |
| Intereses punitorios: la mitad de la tasa del crédito | Banco Nación, el mismo contrato; Banco Hipotecario e ICBC iguales | `mora_mensual` 0,0028 (6,7 % × 0,5 ÷ 12) sobre toda la deuda desde la demanda |
| Un oficial de justicia lleva el mandamiento de intimación de pago | Código Procesal Civil y Comercial de la Nación (juicio ejecutivo y ejecución hipotecaria, arts. 597 a 599) | Momento en tu puerta |
| Base de la subasta | Art. 578 del Código Procesal; la Cámara consideró adecuada una base de dos tercios del valor que estima el martillero (abogados.com.ar) | `base_valor` 0,6667 de lo que vale tu casa |
| Si fracasa por falta de ofertas, la base baja un 25 %; si vuelve a fracasar, sale sin base | Art. 585 del Código Procesal (abogados.com.ar) | `rebaja_desierto` 0,25, `sin_base_tras` 2. Sin base, el precio sale entre la última base y un cuarto menos: **estimación** |
| Las subastas judiciales nacionales y federales de CABA son electrónicas desde el 1-10-2025, con martillero que labra el acta; la Provincia de Buenos Aires también subasta en línea | Acordada 15/2025 de la Corte Suprema; subastas.scba.gov.ar | Momento «Cierra la subasta»: se puede mirar, no ofertar |
| Quien compra paga seña 30 %, comisión del martillero 3 % y arancel 0,25 % | Edictos del Boletín Oficial; Acordada 10/99 | Lo dice el edicto y el correo; no lo paga el jugador |
| De la demanda a la subasta | Sin estadística pública confiable; notas hablan de "varios meses o más de un año" | `meses_remate` [12, 24]: **estimación** |
| Costas (tasa de justicia, honorarios, martillero, edictos) | La tasa de justicia es del 3 % (Ley 23.898) y el Código Civil y Comercial (art. 730) pone un tope de 25 % a las costas: **por verificar** | `costas` 0,08 del saldo: **estimación** |
| Subasta desierta, tope del precio, meses entre subastas, meses para entregar y edades | — | `desierto` 0,25, `tope_precio` 0,9, `meses_nuevo_remate` 2, `meses_entrega` 1, `edad_funcionarios`: **estimaciones**, las aprobadas para Chile (12-12-2026) |
| Refinanciar: el Banco Central obligaba a ofrecer hasta un 25 % más de plazo si la cuota pasaba el tope; para los créditos nuevos es optativo | Com. A 8024 del BCRA (mayo de 2024) | `repactar.anos_extra` [0, 3, 7] con `tope_plazo` 0,25. `acepta` 0,6, `acepta_demandado` 0,35, `edad_maxima_fin` 80 y `meses_entre` 12: **estimaciones**, como en Chile |
| Sumar a la pareja | El crédito admite dos titulares y mide la cuota con los ingresos de los dos (ver «Pedir el crédito entre dos») | `pareja_paga` 0,5 con tope del 25 % de lo que gana: **estimación** del reparto. Acepta con `suma_pareja` (cariño 60, confianza 50) |
| Seguro de desempleo del crédito hipotecario | No encontré ninguno que se ofrezca en Argentina | No existe en el juego |
| Pedirle plata a tu gente | — | Igual que en Chile: **estimación** |

## Tabaco y cáncer (B3, 27-12-2026)

- Cáncer antes de los 75 años: 22,1 % (hombres 24,1 %, mujeres 20,7 %), GLOBOCAN 2022, Argentina. https://gco.iarc.who.int/media/globocan/factsheets/populations/32-argentina-fact-sheet.pdf
- Paquete de 20: $6.150 (Marlboro en lista de precios de kioscos, marzo de 2026, prensa). El dato oficial es la serie de paquetes vendidos de datos.gob.ar, por revisar.

**ESTIMACIÓN (por confirmar):** cigarrillos al día de quien fuma, 10,4, el dato de Chile: no encontramos el de Argentina.
