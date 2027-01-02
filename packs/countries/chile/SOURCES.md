# Fuentes del paquete de Chile

| Dato | Fuente | Nota |
|---|---|---|
| Población de Puente Alto (568.086, usada como peso de nacimiento en miles) | Censo 2024, INE, vía [Emol](https://www.emol.com/noticias/Nacional/2025/03/28/1161836/censo-2024-comunas-mas-menos.html) | Comuna más poblada del país |
| Población extranjera de Puente Alto (29.760, +186 % desde 2017) | [SERMIG, minuta comunal](https://serviciomigraciones.cl/wp-content/uploads/estudios/Minutas-Comuna/RM/Puente-Alto.pdf) | Para futuros eventos de migración |
| Nombres | Registro Civil 2024, vía [BioBioChile](https://www.biobiochile.cl/noticias/servicios/toma-nota/2024/12/06/los-100-nombres-de-ninas-y-ninos-mas-inscritos-el-2024-en-chile-isabella-podria-superar-a-emma.shtml) | Mezclados con nombres comunes de los años 80 y 90 para la generación de los padres (estimación) |
| Apellidos (40 más inscritos 2014-2023) | Registro Civil, vía [CNN Chile](https://www.cnnchile.com/pais/cuales-100-apellidos-mas-inscritos-chile_20240408/) | |
| Edad de la madre | INE, Estadísticas Vitales, vía [La Tercera](https://www.latercera.com/que-pasa/noticia/edad-promedio-en-que-las-mujeres-tienen-su-primer-hijo-en-chile-aumento-casi-tres-anos-en-ultimas-cuatro-decadas/650531/) | Edad promedio al primer hijo: 25 años (2016). Rango 18 a 42 como simplificación |
| Etapas educativas | Sistema educacional chileno (sala cuna, nivel medio, NT1, NT2, básica 1° a 8°, media 1° a 4°); kínder obligatorio por reforma constitucional de 2013 | |
| Gratuidad | Hogares del 60 % de menores ingresos, vía FUAS e institución adscrita ([ChileAtiende](https://www.chileatiende.gob.cl/fichas/43203-gratuidad-en-la-educacion-superior-2018)) | En el juego: `nivel_hogar <= 60` |

| Indicadores de Puente Alto: pobreza por ingresos 13,8 %, multidimensional 22,1 %, hacinamiento 6,9 %, escolaridad 10,4 años | [BCN, reporte comunal](https://www.bcn.cl/siit/reportescomunales/comunas_v.html?anno=2026&idcom=13201) (CASEN 2024, Censo 2024, RSH 2026) | Para calibrar `nivel_hogar`, allegados y subsidios |
| Voto obligatorio desde los 18; multa de 0,5 UTM que cobra el Juzgado de Policía Local | [Meganoticias (2024)](https://www.meganoticias.cl/dato-util/462986-multas-por-no-ir-a-votar-elecciones-municipales-pdp-24-10-2024.html) | Eventos `primera_votacion` y `citacion_policia_local` |
| Línea 4 del Metro llega a Plaza de Puente Alto desde 2005 | [Cooperativa (2005)](https://www.cooperativa.cl/noticias/site/artic/20051130/pags-amp/20051130115251.html) | Evento `viaje_largo` |

| Robo con violencia o intimidación: 3,5 % de los hogares al año | [INE, ENUSC 2024](https://www.ine.gob.cl/sala-de-prensa/prensa/general/noticia/2025/07/07/subsecretar%C3%ADa-de-prevenci%C3%B3n-del-delito-e-ine-presentan-los-resultados-de-la-encuesta-nacional-urbana-de-seguridad-ciudadana-(enusc)-2024) | `robo_celular` usa `probabilidad_anual` 0.02 (estimación por persona, bajada el 14-12-2026 desde 0.04: se roban unos 500 mil celulares al año para 19,8 millones de personas, cerca de 2,5 % por persona, y la noche suma lo suyo aparte) |
| Tabla de mortalidad 0 a 99 años (probabilidad anual de morir por edad y sexo, año 2024; esperanza de vida al nacer 84,3 mujeres y 78,9 hombres) | INE, [Proyecciones de población base 2017](https://www.ine.gob.cl/estadisticas/sociales/demografia-y-vitales/proyecciones-de-poblacion), tablas abreviadas de mortalidad por sexo (N17, 2026-12-06; antes era la tabla de 2011) | Campo `mortalidad` de `country.json` |
| Fecundidad: 1,16 hijos por mujer (2023) y edad promedio de la madre al primer hijo cerca de 29 años | INE, Estadísticas Vitales 2023 | Para calibrar `packs/base/events/familia.json` (en el simulador: ~1,2 hijos por persona y primer hijo a los ~30) |
| Diversidad: 3 % gay o lesbiana, 4 % bisexual y 3 % trans, no binario o de género fluido; 10 % se siente parte de la comunidad LGBT+ | Ipsos, *LGBT+ Pride 2023*, vía [Alturi](https://alturi.org/news_items/sexual-diversity-10-of-chileans-say-they-feel-part-of-the-lgbt-community-and-65-favor-adoption-by-gay-parents) | Campo `diversidad` de `country.json` |

| Inflación estable de 2 % a 4 % al año (meta del Banco Central: 3 % con rango de 2 % a 4 %, vigente desde 2001; promedio 2000-2024 cerca de 3,5 %) | Banco Central de Chile, política monetaria; IPC del INE | Régimen `economia.inflacion.estable` (2 % a 4 %, el rango de la meta) en `economia` de `country.json`. Con los episodios de inflación alta, el juego promedia 3,6 % al año en 300 mundos (de memoria, por verificar con las series del [Banco Central](https://si3.bcentral.cl)) |
| Los precios de los paquetes son los de hoy (2024-2025) | Fuentes de cada monto en este archivo | `indice_inicial` 0.41: al nacer el jugador todo cuesta el 41 % de hoy (como hace 25 años) y, con 3,6 % al año, vuelve a los precios de hoy cerca de sus 25 años (en 300 mundos: entre 0,85 y 1,23 de los precios de hoy a los 25, mediana 0,97) |
| Episodios de inflación alta: 2008 (cerca de 9 %) y 2021-2023 (máximo de 14,1 % en agosto de 2022) | IPC del INE | Régimen `economia.inflacion.alta` (6 % a 13 %), en promedio cada 12 años y por un año y medio (`cambio_anual` 0.08 y 0.55). De memoria, por verificar |
| Inflación muy alta de los años 80 (20 % a 30 % al año, 27 % en 1990) | IPC del INE | Régimen `economia.inflacion.muy_alta` (15 % a 30 %), al que solo se llega con eventos de crisis. De memoria, por verificar |

| Desempleo de 8,5 % en 2024 (promedio del año) | [INE, Encuesta Nacional de Empleo](https://www.ine.gob.cl/sala-de-prensa/prensa/general/noticia/2025/03/20/tasa-de-desocupaci%C3%B3n-anual-fue-8-5-en-2024) | Para calibrar `packs/base/events/empleo.json` y `evento.perder_trabajo`. Entre los jóvenes es mucho más alto (cerca de 20 % de 15 a 24 años, de memoria, por verificar) |
| Densidad de cotización promedio de los afiliados a las AFP: 53,8 % a fines de 2023 (de cada 100 meses, cotizan unos 54) | [Asociación de AFP](https://www.aafp.cl/noticias/densidad-de-cotizacion-promedio-de-afiliados-al-sistema-de-afp-llego-a-538-al-cierre-de-2023) | Meta para `jugador.meses_cotizados` en el simulador. Es menor en las mujeres |
| Informalidad laboral cerca de 27 % de los ocupados (sin contrato ni cotizaciones) | INE, Encuesta Nacional de Empleo, de memoria | `evento.oferta_trabajo_informal` y `jugador.trabajar(sueldo, 'informal')`. Por verificar |
| Sueldo mínimo $539.000 (desde enero de 2026; $529.000 desde mayo de 2025) | Ley 21.751, vía [Dirección del Trabajo](https://www.dt.gob.cl) | `economia.sueldos.minimo`. De memoria, por verificar |
| Sueldo típico $760.000 bruto: la mediana del ingreso de la ocupación principal es cerca de $611.000 líquidos (ESI 2024), que con los descuentos de un trabajador con contrato son unos $760.000 brutos | INE, Encuesta Suplementaria de Ingresos | `economia.sueldos.tipico`. Estimación por revisar con la ESI más reciente |
| Tramos de ingresos de los ocupados (ingreso neto de la ocupación principal) en 2025: 20 tramos de $100.000 hasta $2.000.000 y después $2.000.000-$2.500.000, $2.500.000-$3.000.000 y más de $3.000.000 (4,7 %, 4,3 %, 4,9 %, 4,7 %, 7,5 %, 15,6 %, 10,3 %, 7,7 %, 6,6 %, 4,4 %, 4,5 %, 2,6 %, 2,8 %, 1,6 %, 1,9 %, 2,0 %, 1,1 %, 1,1 %, 1,2 %, 0,9 %, 3,5 %, 1,9 %, 4,3 %); mediana $680.000 | [INE, ESI 2025, presentación de resultados (lámina 19)](https://www.ine.gob.cl/docs/default-source/conferencias/2026/ppt_cc_esi2025.pdf), publicada el 14-07-2026 | `economia.ingresos_del_pais` (D15-3h4): tu sueldo frente al país en la liquidación. Se usan tal cual, en pesos de fines de 2025 |
| Cotización AFP 10 % más comisión (promedio cerca de 1,15 %), salud 7 %, seguro de cesantía 0,6 % (contrato indefinido); tope imponible 87,8 UF (unos $3.500.000) y 131,9 UF para cesantía | DL 3.500, Ley 19.728, [Superintendencia de Pensiones](https://www.spensiones.cl) | `economia.liquidacion.dependiente`. Las cotizaciones del empleador de la reforma de 2025 no se descuentan del sueldo |
| Retención de honorarios 15,25 % en 2026 (sube de a poco hasta 17 % en 2028) | Ley 21.133, [SII](https://www.sii.cl) | `economia.liquidacion.honorarios` |
| Impuesto único de segunda categoría: exento hasta 13,5 UTM, luego 4 %, 8 %, 13,5 %, 23 %, 30,4 %, 35 % y 40 % (desde 310 UTM), con UTM de $69.000 | Ley sobre Impuesto a la Renta, art. 43, [SII](https://www.sii.cl) | `economia.liquidacion.impuesto_mensual` |
| Operación Renta en abril; impuesto global complementario con los mismos tramos que el impuesto único, en UTA (12 UTM, $828.000) | Ley sobre Impuesto a la Renta, arts. 52 y 65, [SII](https://www.sii.cl) | `economia.declaracion_anual`. Quien solo tiene un empleador no está obligado a declarar |
| Honorarios: gastos presuntos de 30 % con tope de 15 UTA; cotizan sobre el 80 % de lo boleteado, y las cotizaciones se pagan con lo retenido | Ley sobre Impuesto a la Renta, art. 50; Ley 21.133 | La tasa de cotización de 17 % (AFP, comisión, salud, seguro de invalidez y accidentes) es una estimación |
| Multa por declarar tarde con impuesto a pagar: 10 %, que sube con los meses, más intereses | Código Tributario, art. 97 n° 2 | `multa_atraso` 0.1, simplificada. Si no declaras, la devolución queda retenida (en el juego, se pierde) |
| Arriendo en Puente Alto: pieza cerca de $250.000 al mes con luz, agua e internet incluidos; departamento de 2 dormitorios entre $365.000 y $480.000 (se usa $420.000); casa de 3 dormitorios la mayoría entre $600.000 y $830.000 (se usa $650.000) | Avisos de [Trovit](https://casas.trovit.cl/arriendo-pieza-puente-alto) y [Mitula](https://casas.mitula.cl/casas/arriendo-departamentos-puente-alto), revisados el 2026-11-10 (pocos avisos: 1 pieza, 3 departamentos, unas 19 casas) | `arriendos` de la comuna en `country.json`. Por afinar con más avisos |
| Contrato de arriendo: 12 meses, un mes de garantía que se devuelve al irse y reajuste por IPC cada 6 meses | Práctica habitual de los contratos en Chile, de memoria | `economia.vivienda`. Por verificar |
| Gastos del mes (`economia.gastos`): cuentas $100.000; gastos de los hijos $110.000 cada uno; micro y metro $45.000; gastos personales $60.000; aporte a la casa de los papás $80.000 | Estimaciones de memoria, guiadas por la Encuesta de Presupuestos Familiares (INE, IX EPF) y la canasta básica del Ministerio de Desarrollo Social | Por calibrar con la EPF. Con estos montos, vivir solo en Puente Alto con el sueldo típico no alcanza, y en pareja sí |
| Supermercado: canasta básica de alimentos $90.384 por persona al mes (abril de 2026, 2.000 kcal al día, consumo del primer quintil) | [Informe CBA abril 2026](https://observatorio.ministeriodesarrollosocial.gob.cl/storage/docs/cba/nueva_serie/2026/Informe_CBA_2026_04.pdf), Ministerio de Desarrollo Social y Familia (metodología 2024, IX EPF) | `compra.basica` en `economia.supermercado` |
| "Lo justo" ($73.152) y "con antojos" ($107.616) | Del mismo informe (Anexo 2): los ultraprocesados y la comida comprada fuera suman $12.754 de los $66.896 de la canasta (19,1 %, a precios de marzo de 2022), y la canasta ya los recortó a la mitad. "Lo justo" es la canasta sin ellos; "con antojos" les devuelve la mitad recortada (como compra de verdad la gente del primer quintil). Ambos llevados a abril de 2026 con la misma proporción | `compra.justa` y `compra.con_antojos`. Aproximación: el informe ajusta después a 2.000 kcal |
| Hijos en la compra: comen lo mismo que un adulto | La canasta chilena es por persona, sin distinguir edad | `factor_hijo: 1` |
| Plan del celular: prepago $5.990 al mes (WOM Plan Zero: 50 GB y 500 minutos, se renueva cada 30 días) | [wom.cl/prepago](https://www.wom.cl/prepago/), revisado el 2026-11-11 | `servicio.celular.prepago` |
| Plan mensual $12.990 (Movistar Plan Libre 350, 350 GB) y plan con gigas libres $20.990 (Movistar Plan Libre 900, con roaming) | [Movistar, planes](https://ww2.movistar.cl/movil/planes-portabilidad/), precios válidos en noviembre de 2026 | `servicio.celular.plan` y `servicio.celular.plan_ilimitado` |
| Transporte: micro $795 por viaje y metro en hora punta $895 (un viaje combinado micro + metro paga la tarifa más alta). Al mes se cuentan 44 viajes (ida y vuelta, 22 días hábiles): micro $34.980 y micro + metro $39.380 | [En Cancha, tarifas desde el 22-02-2026 (Panel de Expertos)](https://www.encancha.cl/enlahora/movilidad/2026/02/20/confirman-alza-de-25-en-el-transporte-publico-de-santiago-estas-seran-las-nuevas-tarifas-a-contar-de-este-domingo/) | `servicio.transporte.bus` y `servicio.transporte.bus_y_metro`; a pie, $0 |
| Internet de la casa: fibra básica $14.990 al mes (Movistar 600 Mb) y fibra rápida $19.990 (Movistar 1 Gb), precio de lista sin descuentos | [cuantomecuesta.com, precios de abril de 2026](https://cuantomecuesta.com/cl/internet/) | `servicio.internet.basico` y `servicio.internet.rapido`. Al sacar el internet de las cuentas, `gasto.chile.cuentas` baja de $100.000 a $85.000 (luz, agua y gas; sigue siendo una estimación hasta tener su propio módulo) |
| Cuentas de luz, agua y gas (`servicio.cuentas`), según cómo usa la casa el jugador. **Normal $134.690**: luz $60.100 (cuenta típica de Santiago desde julio de 2026), agua $20.590 (15 m³, cuenta típica según la SISS) y gas 2 balones de 15 kg a $27.000. **Cuidando $90.070**: luz 180 kWh a $236 el kWh ($42.480), agua 15 m³ ($20.590) y 1 balón ($27.000). **Sin cuidar $246.247**: el doble de luz ($120.200), el agua de un verano con sobreconsumo (32 m³, $45.047) y 3 balones ($81.000) | Luz: [El Mostrador, 25-07-2026](https://www.elmostrador.cl/datos-utiles/2026/07/25/alza-de-la-luz-en-julio-el-monto-exacto-que-subira-tu-cuenta-si-vives-en-santiago-o-regiones/) y [Reporte Minero, 25-06-2026 ($236/kWh BT1)](https://www.reporteminero.cl/noticia/noticias/2026/06/costo-calefaccion-electrica-chile-tarifa-luz); agua: [The Clinic citando a la SISS, 29-09-2025](https://www.theclinic.cl/2025/09/29/cuentas-del-agua-en-santiago-subiran-durante-el-verano-por-nuevo-limite-de-sobreconsumo-hogares-con-jardin-o-piscina-seran-los-mas-afectados/); gas y consumo de 180 kWh: [cuantomecuesta.com, abril de 2026](https://cuantomecuesta.com/cl/gas/) (fuente débil, confirmada por el tope de $27.000 del cupón de gas) | Reemplaza `gasto.chile.cuentas` (era una estimación). Falta la tarifa oficial de Aguas Andinas por m³ |
| Aporte a la casa de la familia (`gasto.chile.aporte_casa`): lo decide el jugador mientras vive con su familia y trabaja. Nada, la décima parte, la cuarta parte o la mitad de su sueldo líquido | Decisión del jugador (eventos `evento.aporte_a_la_casa` y `evento.revisar_aporte_a_la_casa`) | Reemplaza el monto fijo estimado de $80.000 |
| Jardín de los hijos (`servicio.jardin_hijos`, por cada hijo de 0 a 3 años en casa): en casa $0; jardín público (JUNJI o Integra) $0; jardín particular $427.957 al mes | Jardín particular: promedio de la Región Metropolitana 2025 del estudio "Guía Útil Valores Sala Cuna 2025" de Pluxee, citado por T13 el 13-02-2025 (la sala cuna sola, hasta los 2 años, cuesta $487.295). JUNJI e Integra son gratis | Se usa el valor del jardín para los 4 años de 0 a 3 (simplificado: la sala cuna cuesta un poco más). Elegido por el jugador en `evento.elegir_jardin_hijos` |
| Colegio de los hijos (`servicio.colegio_hijos`, por cada hijo de 4 a 17 años en casa): gratuito $0; con copago $34.912; particular pagado $300.000 al mes | Copago: promedio mensual de los colegios que siguen cobrando financiamiento compartido, Libertad y Desarrollo, Temas Públicos Nº 1656 (sept. 2024). Particular pagado: mensualidad promedio de básica de cuantomecuesta.com (abril 2026; rango $250.000 a $380.000; media $350.000) | El particular es una estimación de un sitio de precios, no una encuesta oficial: conviene cambiarla por datos del Mineduc si aparecen. Reemplaza el monto fijo estimado de $110.000 por hijo. Falta: ropa, salud y pañales por hijo (la comida ya está en la compra del supermercado con `factor_hijo`) |
| Gastos personales (`servicio.personales`: ropa y calzado, recreación, restaurantes y cuidado personal), por persona al mes. **Normal $93.900**: lo que gasta un hogar de Gran Santiago dividido por 3 personas (vestuario $43.975, recreación $71.190, restaurantes $106.397 y cuidado personal $59.872 por hogar). **Lo justo $42.000**: lo mismo en el quintil I (2,8 %, 3,2 %, 4,3 % y 3,7 % de $901.162 por hogar, dividido por 3). **Con gustos $165.800**: el quintil V (2,8 %, 5,4 %, 8,0 % y 3,7 % de unos $2,5 millones, dividido por 3) | [INE, IX EPF 2021-2022, síntesis de resultados](https://www.ine.gob.cl/docs/default-source/encuesta-de-presupuestos-familiares/publicaciones-y-anuarios/ix-epf-(octubre-2021---septiembre-2022)/sintesis-de-resultados-ix-epf.pdf) y [presentación (3,0 personas por hogar)](https://www.ine.gob.cl/docs/default-source/encuesta-de-presupuestos-familiares/publicaciones-y-anuarios/ix-epf-(octubre-2021---septiembre-2022)/presentacion-de-resultados-ix-epf.pdf) | Reemplaza `gasto.chile.personales` ($60.000 estimado). Precios de marzo de 2022: por actualizar con el IPC |
| Cuenta en la AFP: el 10 % del sueldo va al fondo; el resto del descuento (cerca de 1,15 %) es comisión y seguro de invalidez | DL 3.500, [Superintendencia de Pensiones](https://www.spensiones.cl) | `parte_a_la_cuenta` 0.897 (10 / 11,15). Honorarios cotizan 10 % para la pensión sobre el 80 % de lo boleteado (Ley 21.133) |
| Seguro de Cesantía (`economia.seguro_desempleo`): con contrato indefinido el trabajador pone 0,6 % y el empleador 2,4 % (1,6 % a la Cuenta Individual y 0,8 % al Fondo Solidario). Para cobrar de la cuenta se piden 10 cotizaciones (5 con plazo fijo); los pagos salen del sueldo promedio de los últimos 10 meses: 70 % el primero, 60 % el segundo y van bajando mientras haya saldo. El Fondo de Cesantía Solidario completa solo si el despido no fue culpa del trabajador (necesidades de la empresa, quiebra), con las 3 últimas cotizaciones seguidas con el mismo empleador: 5 pagos, el primero entre $301.201 y $1.004.003 (vigentes hasta febrero de 2027). Al pensionarse, el saldo se retira de una vez | Ley 19.728, [ChileAtiende](https://www.chileatiende.gob.cl/fichas/62932-seguro-de-cesantia), [Redimin 2026](https://www.redimin.cl/fondo-de-cesantia-solidario-2026-revisa-como-recibir-hasta-1-004-003-en-el-primer-pago) | **Por verificar en afc.cl:** desde el 3º pago (45, 40, 35 y 30 %) las fuentes no coinciden; el mínimo y máximo de los pagos 2 a 5 se calculan bajando en la proporción del porcentaje; el fondo pide 10 o 12 cotizaciones en 24 meses según la fuente (se usan las 10 de la cuenta). Desde el paso 1b hay contratos a plazo fijo (`economia.contratos`), pero el seguro todavía los trata como indefinidos (pide 10 cotizaciones y no 6, y el empleador no paga el 3 % completo); el término de un plazo fijo no da Fondo Solidario, no se pide la inscripción en la Bolsa Nacional de Empleo (lo dice el correo) y la cuenta no gana rentabilidad |
| Costo de un funeral (N14): con sepultura cerca de $2.350.000 y con cremación cerca de $2.150.000 (incluye funeraria, mediana $782.428, y cementerio o crematorio) | Fiscalía Nacional Económica, estudio de mercado de servicios funerarios (2021) | `events/duelo.json` (`evento.chile.duelo.funeral`): $2.850.000 con sepultura y $2.600.000 con cremación (unos 21 % más, por los precios de 2021 a hoy). **Por verificar** con precios de funerarias de hoy |
| Cuota mortuoria: 15 UF (cerca de $590.000) para quien paga el funeral, si quien murió tenía fondos en una AFP | DL 3.500, art. 88; [Superintendencia de Pensiones](https://www.spensiones.cl) | En el funeral se devuelve `precio(590000)` si la persona tenía meses cotizados |
| Permiso por fallecimiento: 10 días corridos por un hijo, 7 por cónyuge o conviviente civil, 4 días hábiles por padre, madre o hermano; pagado, y fuero de un mes | Código del Trabajo art. 66, Ley 21.441 | `evento.chile.duelo.permiso` (solo con contrato). El permiso por la pareja queda fuera: la ley lo da solo con matrimonio o acuerdo de unión civil, y el juego todavía no los distingue en este momento |
| Rentabilidad real de los fondos: entre 3 % y 5 % al año en promedio desde 2000, según el fondo | Superintendencia de Pensiones, de memoria | `rentabilidad_real_anual` 0.035. Por verificar |
| Pensión Garantizada Universal: $224.004 al mes (febrero 2025), completa con pensión base hasta $789.139 y nada desde $1.252.602 | Ley 21.419, [ChileAtiende](https://www.chileatiende.gob.cl), de memoria | `pension_universal`. La reforma de 2025 (Ley 21.735) la sube a $250.275, primero para mayores de 82. Falta el requisito de no estar en el 10 % más rico. Por verificar |
| CAE: interés de 2 % al año en UF, se paga en 10, 15 o 20 años desde 18 meses después de egresar; la cuota no puede pasar del 10 % del sueldo | Ley 20.027 y Ley 20.634 (2012), [Comisión Ingresa](https://www.ingresa.cl) | `deuda.chile.cae`: 180 cuotas, se cobra al dejar de estudiar (sin los 18 meses de gracia ni el tope del 10 %). Se pide año a año en la matrícula de marzo: el 80 % del arancel (estimación del arancel de referencia; la diferencia, la "brecha", se paga cada mes con `servicio.arancel.brecha_*`). El proyecto FES lo reemplazaría |
| Crédito de consumo: tasas entre 20 % y 40 % al año; la tasa máxima convencional para créditos pequeños es cerca de 40 % | [CMF](https://www.cmfchile.cl), de memoria | `deuda.chile.consumo`: 30 % al año en 36 cuotas. Por verificar |
| DICOM: una deuda impaga se informa después de unos 90 días de mora; al pagarla se borra (Ley 20.575) | Ley 19.628 y Ley 20.575 | `meses_para_moroso` 3 |
| Tarjetas de crédito: interés cercano al máximo convencional (sobre 40 % al año para montos pequeños); pago mínimo de alrededor de 5 % de la deuda | [CMF](https://www.cmfchile.cl), Ley 20.715, de memoria | `deuda.chile.tarjeta`: 40 %, pago mínimo 5 % con al menos 20.000. Por verificar |
| Repactación: el banco da nuevos plazos a una deuda atrasada; al quedar al día, deja de informarse como morosa | Práctica bancaria, Ley 20.575 | `cuotas_repactacion`: 48 para consumo y 36 para tarjeta. Sin costo extra (en la realidad suele subir la tasa) |
| Para repactar, el banco pide acreditar ingresos (liquidaciones de sueldo o boletas) | Práctica bancaria | `repactar_con_trabajo`: sin trabajo no se puede repactar |
| Castigo: el banco da por perdido un crédito de consumo a más tardar 6 meses después de vencido; desde ahí deja de contar intereses en sus libros, aunque la deuda se sigue cobrando y sigue en DICOM | CMF, Compendio de Normas Contables para Bancos, capítulo B-2, de memoria | `meses_para_castigo` 6 en consumo, línea de crédito y tarjeta (no en el CAE, que cobra la Tesorería). Simplificado: castigada, la deuda no suma intereses ni reajustes, y la línea de crédito se cierra. Por verificar |
| Recesiones en Chile: 1975, 1982-83 (la peor, con desempleo sobre 20 %), 1999, 2009 y 2020; unas 5 en 50 años, de alrededor de un año | Banco Central de Chile, de memoria | `ciclo`: de normal a recesión 0,1 al año; de recesión a crisis 0,1. Por calibrar |
| Caída de los fondos de pensión: en 2008 el fondo C cayó cerca de 20 % y el A cerca de 40 %; en 2020, el C cerca de 10 % por unos meses | Superintendencia de Pensiones, de memoria | `golpe_fondos` -0,08 en recesión y -0,2 en crisis (sin la recuperación rápida que suele venir después). Por verificar |
| Despidos en recesión y crisis | Encuesta Nacional de Empleo (INE), estimación | `evento.despido_crisis` con 0,07 al año mientras no es fase normal, además de los despidos de siempre; en crisis no aparecen trabajos nuevos sin título |
| Prescripción: la acción para cobrar una deuda prescribe en general a los 5 años sin cobro judicial, y DICOM no puede informar deudas de más de 5 años | Código Civil art. 2515, Ley 19.628 art. 18 | `meses_prescripcion` 60, simplificado: en el juego prescribe siempre (en la realidad el cobro judicial la interrumpe) |
| Herencia: heredan los hijos y el cónyuge o conviviente civil, que recibe el doble que cada hijo (y no menos de un cuarto); sin hijos, el cónyuge con los padres | Código Civil arts. 988 y 989; Ley 20.830 (Acuerdo de Unión Civil) | `herencia.porciones_pareja` 2. Simplificado: sin hijos, la pareja hereda todo y sin el mínimo de un cuarto |
| Las deudas se heredan, pero el heredero puede aceptar con beneficio de inventario (paga solo hasta lo que recibe) o repudiar la herencia | Código Civil arts. 1247 y 1225 | `beneficio_inventario` true: el juego asume que el heredero se protege |
| Herencia con testamento: la mitad es legítima (se reparte por ley), un cuarto es de mejoras (solo para hijos, nietos o cónyuge) y un cuarto de libre disposición | Código Civil arts. 1167, 1184 y 1195 | `libre_disposicion` 0,25 y `mejoras` 0,25: quien deja testamento le deja las dos cuartas al hijo o nieto que más quiere (cariño menos rencor) |
| Tu testamento (idea 18): testamento abierto ante notario y tres testigos; el notario lo inscribe en el Registro Nacional de Testamentos del Registro Civil. La cuarta libre puede ir a cualquier persona o institución; la de mejoras solo a hijos, nietos o cónyuge | Código Civil arts. 1014, 1184 y 1195; Ley 19.903 (Registro de Testamentos); arancel de inscripción del Registro Civil $29.014 | `testamento.formas` notaría `costo` 84014 = $55.000 de la notaría (**estimado**: las notarías cobran entre $30.000 y $80.000) + $29.014 del Registro Civil. El juego lo ofrece desde los 18 años (la ley chilena lo permite antes). `fundaciones` son tipos de causa (niñez, personas mayores, situación de calle, animales), sin nombrar instituciones reales |
| Cuánta gente deja testamento | No encontramos cifra chilena (México: 4,7 %, Registro Nacional de Testamentos 2025) | `con_testamento` 0,1: **estimado** |
| Derecho de representación: los hijos de un hijo que murió antes heredan su parte | Código Civil art. 984 | Se reparten la parte de su papá o mamá en partes iguales |
| Dueños de la vivienda donde viven: jefes de hogar de 60 años y más 75,7 %; de 18 a 59, 48,4 % | Casen 2022, Personas Mayores, cuadro 84 | `casa_propia`: desde los 30 años 0,484 y desde los 60, 0,757. Antes de los 30, 0 (**estimado**: quien es joven casi nunca es dueño ni jefe de hogar). La casa es la de las familias de su comuna con su nivel del hogar (`casa_familia`) a su precio de venta |
| Con pareja, la mitad de la casa ya es de la pareja | Sociedad conyugal, Código Civil art. 1774 | A la herencia entra la mitad de la casa. Simplificado: lo mismo con conviviente civil |
| Menor de edad que hereda: sus bienes los administra quien tiene la patria potestad | Código Civil art. 250 | Lo heredado queda guardado y se entrega a los 18 años |
| El CAE se extingue si el deudor muere (seguro de desgravamen) | Ley 20.027, de memoria | `se_extingue_al_morir` en `deuda.chile.cae`. Por verificar |

## Estimaciones por revisar

- **Jubilación (`anos_de_pension` 22, y desde N17 `anos_de_pension_mujeres` 27 y `anos_de_pension_hombres` 19):** el fondo se reparte como una renta vitalicia al 3,5 % real, por los años que vive en promedio quien se jubila (INE 2024: una mujer de 60 vive 26,8 años más; un hombre de 65, 19,2); el retiro programado real baja con los años. No hay lagunas de cotización: en el juego se cotiza todo mes con contrato. Con el mercado laboral (desempleo, trabajo informal, cuidar a los hijos), en 500 vidas hasta los 85 la pensión mediana (propia + PGU) bajó de unos $650.000 a unos $487.000 al mes en dinero de los paquetes. Sigue más alta que la real (la mediana de las pensiones de vejez de las AFP es cerca de $250.000, más la PGU), porque en el juego se cotiza el 62 % de los meses y en la realidad cerca del 54 %. Tampoco están las cotizaciones del empleador de la reforma de 2025.

- **Irse de la casa (`evento.irse_de_la_casa`, `vida_previa` a los 28):** probabilidad de 0,2 al año desde los 20 si trabaja o tiene pareja. En el simulador, el 30 % vive por su cuenta a los 25 y el 77 % a los 50. Según la CASEN, la mayoría de los jóvenes chilenos se va después de los 25: conviene calibrarlo.
- **Estrés financiero:** 1 punto de felicidad menos por cada mes en rojo. En el simulador, el 39 % de las vidas tiene algún mes en rojo antes de los 50 y el 11 % termina en rojo.

- **Sueldos (`relativo_sin_titulo` 0,85 y reajuste anual):** quien no tiene título gana un 85 % del sueldo típico, y los sueldos se reajustan una vez al año con el IPC. Son estimaciones.

- **Mercado laboral (`packs/base/events/empleo.json`, `evento.perder_trabajo`, `evento.trabajo_sin_titulo`, `evento.trabajo_adulto` y el primer trabajo de cada carrera):** todas son probabilidades por año, ajustadas con el simulador. Encontrar trabajo sin título: 0,6 (con contrato) y 0,8 de oferta informal; con título: 0,9 (software y contabilidad) y 0,75 (psicología). Perder el trabajo: 0,08 desde los 25 (0,14 de fin de contrato a plazo fijo antes de los 25); el informal se termina con 0,25 y pasa a contrato con 0,08. Dejar de buscar: 0,4 al año entre quienes buscan, y volver a buscar: 0,25. Dejar el trabajo para cuidar a los hijos: 0,2 desde la calibración N8, y volver a buscar 0,12 al año (no depende del sexo: depende de la personalidad y de si el trabajo es informal). En 1000 vidas hasta los 25: trabaja el 79 % (antes 97,5 %; la ocupación real a esa edad es cerca de 65 a 70 %), el 17 % trabaja informal y el desempleo es de 14,6 %. En 500 vidas hasta los 85: se cotiza el 62 % de los meses entre los 18 y los 65 (real: 54 %). (Estos números son de antes de la calibración N7; ver "Calibración con datos reales".)

- **Relaciones (`packs/base/events/relaciones.json`, `packs/base/seeds/relaciones.json`):** las probabilidades por año (amigo nuevo en el colegio 0,45; de adulto 0,15; juntarse con amigos 0,6; pelear 0,12; pedir plata prestada 0,12; colega nuevo 0,6; rival 0,06; discutir con la pareja por plata 0,6 si llevan 2 meses en rojo; separarse cuando la pareja guarda rencor de 35 o más y cariño bajo 70: 0,6) y los puntos que suma o resta cada opción son estimaciones ajustadas con el simulador. En 1000 vidas hasta los 25: el 92 % tiene amigos (3,1 en promedio), el 9 % tiene un rival y el cariño promedio de la madre es 78. En 200 vidas hasta los 85, el 5,5 % se separa porque su pareja ya no aguanta el rencor. Faltan datos reales para calibrar: por ejemplo, cuántos amigos cercanos declaran los chilenos por edad (encuestas de bienestar del INE o del PNUD) y las causas de separación.

- **Adultez y vejez (`packs/base/events/adultez.json`, `packs/base/seeds/salud.json`):** jubilación con `ley.edad_jubilacion_mujeres` (60) y `ley.edad_jubilacion_hombres` (65) del DL 3.500; Pensión Garantizada Universal desde los 65 (Ley 21.419, 2022), en `ley.pension_garantizada_edad`. Las probabilidades por año (despido 0,04; hipertensión 0,02 desde los 40; diabetes 0,012 desde los 45; cáncer 0,006 desde los 50, cambiado el 27-12-2026 por el dato de GLOBOCAN, ver "Chequeo, tabaco y cáncer") son estimaciones para acercarse a la Encuesta Nacional de Salud 2016-2017 (hipertensión 27,6 % y diabetes 12,3 % de los adultos, mucho más en mayores de 65). En 1000 vidas hasta los 85: la mitad tiene hipertensión, 3 de cada 10 diabetes, y el 63,5 % muere antes de los 85 (antes de este cambio, 60 %). Conviene calibrar con la ENS y el registro de cáncer.
- **Adopción (`evento.conversar_adopcion`, `evento.llega_adopcion` y `adopcion_anual`):** la Ley 19.620 pide adoptantes de 25 a 60 años, y desde la Ley 21.400 (2022) las parejas del mismo sexo pueden adoptar. La espera (probabilidad 0,35 al año, unos 3 años en promedio) y `adopcion_anual` 0,03 son estimaciones; conviene revisarlas con los datos del Servicio Mejor Niñez. Las parejas de mujer y hombre también pueden conversar de adoptar si no tienen hijos y la mujer pasó los 42.
- **Eventos de diversidad (`packs/base/events/diversidad.json`):** las probabilidades por año (descubrirse 0,25 a 0,35; salir del clóset 0,15; discriminación 0,1; aceptación de la familia con el tiempo 0,2) son estimaciones. La reacción de la familia depende de la personalidad de la madre (o del padre si no está): apertura + amabilidad de 90 o más apoya; menos, le cuesta. Conviene calibrar con estudios del Movilh y de Todo Mejora.
- **Diversidad (`diversidad` en `country.json`):** de la encuesta Ipsos se dejaron fuera quienes no respondieron, se sumó pansexual a bisexual, se agregó 1 % de asexuales y el 3 % trans/no binario se repartió en 1 % trans y 2 % no binario. Conviene revisar con datos oficiales (el Censo 2024 preguntó por primera vez por orientación e identidad).

- **Leyes (`leyes` en `country.json`), anotadas de memoria y por verificar en [Ley Chile (BCN)](https://www.bcn.cl/leychile):** mayoría de edad 18; voto obligatorio desde los 18 (reforma de 2022); divorcio (Ley 19.947, 2004); matrimonio igualitario con adopción para parejas del mismo sexo (Ley 21.400, 2022); identidad de género desde los 14 años (Ley 21.120, 2018; de 14 a 17 se hace en tribunales de familia con apoyo de los padres, y solo permite femenino o masculino, por eso `ley.genero_registral_no_binario` es `false`); ley antidiscriminación (Ley 20.609, "Ley Zamudio", 2012); aborto por tres causales (Ley 21.030, 2017); edad legal de jubilación 65 hombres y 60 mujeres (DL 3.500).

- **Familia no jugada (`familia_no_jugada` en `country.json`):** pareja 0,15 al año, hijo 0,07 al año y separación 0,03 al año, ajustadas con el simulador para que los hijos no jugados lleguen a los 50 años con ~1,2 hijos en promedio, como la fecundidad del INE.
- **Familia (`packs/base/events/familia.json`):** las probabilidades de conocer pareja (0,3 al año), de conversar sobre hijos (0,4), de lograr el embarazo al buscarlo (0,6), de embarazo no planificado (0,03) y de crisis de pareja (0,06) son estimaciones ajustadas para acercarse a la fecundidad del INE. Falta calibrar con CASEN cuántas personas viven en pareja a cada edad (hoy ~78 % a los 45, probablemente alto).

- **Mortalidad desde los 100 años:** la tabla del INE de 2024 llega a los 99; a los 100 se usa la de los 99 y las filas de 105 y 110 siguen extrapoladas (cada 5 años sube ~1,5 veces) hasta la muerte segura.

- **Probabilidades anuales sin estadística exacta:** temblor fuerte que se siente en Santiago (0.15, como máximo uno al año; antes 0.3, que se sentía casi todos los años), temporal que inunda la calle (0.25) y un 18 memorable (0.35).

- **Nivel de hogar de Puente Alto (10 a 65):** comuna popular y de clase media baja, con sectores de alta vulnerabilidad como Bajos de Mena. CASEN 2024 da 13,8 % de pobreza por ingresos y 22,1 % multidimensional: hay que llevar esos números a la distribución de `nivel_hogar`.
- **Solo una comuna:** la fase 1 parte en Puente Alto. Las demás comunas de Santiago se suman después de investigarlas.
| Trabajadores con contrato según tamaño de empresa: las grandes concentran cerca de la mitad, y micro, pequeñas y medianas el resto | SII (estadísticas de empresas) y CASEN, de memoria | `empresas.tamanos.peso`: micro 0,15, pequeña 0,2, mediana 0,15, grande 0,5. Por verificar |
| Brecha de sueldos por tamaño: en las grandes se gana bastante más que en las micro por el mismo trabajo | Encuesta Longitudinal de Empresas y ENE (INE), de memoria | `sueldo_relativo`: micro 0,75, pequeña 0,9, mediana 1, grande 1,15. Por verificar |
| Cierre de empresas: cada año cierra cerca de 1 de cada 10 microempresas; mucho menos en las grandes. En las recesiones aumentan las quiebras | SII (dinámica empresarial), Superintendencia de Insolvencia y Reemprendimiento, de memoria | `quiebra_anual`: micro 0,1, pequeña 0,05, mediana 0,03, grande 0,015; `quiebras` 1,8 en recesión y 3 en crisis. Por verificar |
| Empresas que cambian de tamaño: unas pocas crecen cada año, y algunas se achican | SII (dinámica empresarial), estimación | `crece_anual` 0,03 a 0,04 y `achica_anual` 0,02 a 0,05. Por calibrar |
| Cargos que existen según el tamaño: una microempresa no tiene gerencias | Estimación | `cargo_maximo`: micro hasta el tercer cargo (por ejemplo senior), pequeña el cuarto, mediana el quinto, grande sin tope |

## Calibración con datos reales (N7, 2026-11-06)

El simulador ahora mide trabajo, estudio, búsqueda y jubilación **solo entre los que siguen vivos** (antes contaba como "trabajando" a quien murió con trabajo, y por eso parecía que el 20 % trabajaba a los 85). Cada fila es de 400 vidas por edad, con `dotnet run --project tools/MistakesLife.Simulator -- 400 <edad>`.

| Dato real | Fuente | En el juego antes → ahora | Qué se ajustó |
|---|---|---|---|
| Asistencia neta a la educación superior (18 a 24 años): 44,3 % | [CASEN 2024, Situación educacional](https://bid-ckan.ministeriodesarrollosocial.gob.cl/dataset/f3a35d5e-ea19-4bc3-bf65-644b86d84d98/resource/767315ba-9486-43e5-964c-80ca0a6861d1/download/informe-educacion-casen-2024.pdf) | A los 21: estudia el 36 % | `packs/base/events/estudios.json` |
| Las carreras duran en la práctica cerca de un 30 % más que lo formal; en primer año se va o se cambia cerca de 1 de cada 4 | SIES (Mineduc), duración real y retención de primer año, de memoria. Por verificar | A los 25 estudia 0,8 % → 13,6 %; desertan ~12 % y otros se cambian de carrera | `evento.estudios.semestre_pesado` (0,6 al año: aguantar o botar un ramo), `evento.estudios.ramo_reprobado` (0,3 al año), `evento.estudios.dudas_de_carrera` (0,6 al año en los dos primeros semestres, una vez) |
| Muchos entran a estudiar de adultos, en vespertino, mientras trabajan | SIES, matrícula por edad, de memoria. Por verificar | Con título a los 45: 47 % → 44 % | `evento.estudios.volver_a_estudiar` (0,25 al año de los 19 a los 40, y la opción "no" pesa más con la edad) |
| Ocupación de los 25 a los 29 años: cerca de 70 %; de los 15 a los 64: 64 % | ENE (INE), estimación a partir de [Escuela de Gobierno UC, Incidencia N°1 (2025)](https://gobierno.uc.cl/wp-content/uploads/2025/08/INCIDENCIA_N1.pdf) | A los 25: 82 % → 73 % | Sale solo de que más gente siga estudiando |
| Ocupación por edad 2024: 60 a 64, 57,7 %; 65 a 69, 35,9 %; 70 y más, 12,4 % | ENE 2024, en el [Reporte 38 del Observatorio del Envejecimiento UC](https://observatorioenvejecimiento.uc.cl/wp-content/uploads/2025/07/CF1096-Disen%CC%83o-reporte-38-_Fuerza-laboral-envejecida-entre-la-extensio%CC%81n-de-la-vida-laboral-y-la-informalidad-persistente_-copia.pdf) | A los 63: 51 % → 68 %; a los 67: 17 % → 37 %; a los 72: 11 % → 15 %; a los 77: 4 %; a los 82: 1 % | `evento.jubilacion` ahora permite jubilarse y seguir trabajando (más si la pensión estimada es baja), y la opción de dejar de trabajar pesa más con la edad y con mala salud; nuevo `evento.dejar_de_trabajar_vejez` para quien cobra pensión y sigue trabajando |
| Sueldo mediano en Chile: cerca de 600 mil pesos | ESI (INE), de memoria | A los 45: 646 mil → 644 mil | Sin cambios (se vigiló que no subiera al haber más titulados) |

Lo que todavía no cuadra y queda para otra ronda:
- ~~Inactividad entre los 30 y los 60~~ y ~~trabajo informal en la vejez~~: resueltos en la segunda ronda (abajo).
- **Pensiones:** la mediana (propia + PGU) a los 67 es ~578 mil en dinero de los paquetes. Hay que compararla con los datos de la Superintendencia de Pensiones.
- ~~Mortalidad~~: resuelta en la quinta ronda (N17, abajo).

### Segunda ronda (N8, 2026-11-06)

En Chile, cerca de 1 de cada 4 personas de 25 a 59 años no trabaja. La mayoría está fuera de la fuerza de trabajo por cuidar a la familia o por razones de salud, y solo una parte está buscando trabajo (ENE del INE, de memoria; por verificar con los cuadros de "inactivos por razón"). En el juego casi todos trabajaban.

| Dato real | Fuente | En el juego antes → ahora | Qué se ajustó |
|---|---|---|---|
| Ocupación: 35 a 44 años, ~76 %; 45 a 54, ~74 %; 55 a 59, ~67 %; 60 a 64, 57,7 % | ENE 2024 (INE); el tramo de 60 a 64 viene del Reporte 38 del Observatorio del Envejecimiento UC y los demás son de memoria, por verificar | A los 35: 84 % → 80 %; a los 45: 83 % → 73,5 %; a los 55: 77 % → 70 %; a los 63: 68 % → 58 % | `evento.cuidar_hijos_en_casa` 0,08 → 0,2 al año; `evento.volver_a_trabajar_tras_cuidar` 0,2 → 0,12, y sin hijos menores ya no se puede "esperar" |
| Cuidar a un familiar mayor y dependiente es una razón común para dejar de trabajar, sobre todo de los 45 a los 64 | Encuesta Nacional de Discapacidad y Dependencia (ENDIDE 2022) y CASEN, de memoria. Por verificar | A los 63, el 6 % está cuidando a su mamá o a su papá | Nuevo `evento.cuidar_familiar`: 0,3 al año si la mamá o el papá tiene 75 años o más y salud bajo 45. Se vuelve a buscar trabajo (0,6 al año) cuando ya no hace falta |
| Enfermedad o invalidez: otra razón común para no trabajar | ENE (INE), de memoria | Pocas vidas, porque la salud baja sobre todo en la vejez | Nuevo `evento.dejar_trabajo_por_salud` (salud bajo 35, 0,35 al año) y `evento.volver_a_trabajar_tras_salud` (salud 45 o más, 0,5) |
| La mayoría de los mayores de 65 que trabajan son informales | Reporte 38 del Observatorio del Envejecimiento UC (ENE 2024 y CASEN 2022) | De los que trabajan a los 72, informales: 0 % → ~55 %; a los 77, ~80 % | Nuevo `evento.pololito_vejez` (0,06 al año entre jubilados de 61 a 79 con salud 40 o más, a medio sueldo mínimo, sin contrato). Los jubilados ya no pasan a contrato desde un informal ni quedan "buscando trabajo" (`evento.dejar_de_buscar_jubilado`) |
| Ocupación a los 70 y más: 12,4 % | ENE 2024 | A los 72: 15 % → 17 %; a los 77: 4 % → 8 % | Con los pololitos |

Queda pendiente: pensiones (Superintendencia de Pensiones) y mortalidad (tabla del INE más reciente).

### Tercera ronda: la vejez por tramos (N15, 2026-12-05)

El simulador ahora anota en cada cumpleaños si la persona trabaja, si es sin contrato y si busca, y el informe trae la tabla "Trabajo por tramo de edad". Se compara por tramos, como las encuestas, y no una sola edad al final. Medido con `dotnet run --project tools/MistakesLife.Simulator -- 200 85` (años vividos de todas las vidas en el tramo).

| Dato real | Fuente | En el juego antes → ahora | Qué se ajustó |
|---|---|---|---|
| Ocupación por tramo 2022: 25-34, 75,0 %; 35-44, 79,1 %; 45-54, 74,4 %; 55-64, 61,3 %; 65 y más, 19,4 %. Desocupación: 25-34, 8,8 %; 35-44, 6,6 %; 45-54, 6,4 %; 55-64, 6,2 %; 65 y más, 4,6 %. Ocupación informal: 45-54, 30,7 %; 55-64, 38 %; 65 y más, 64,4 % | CASEN 2022, [Resultados Trabajo](https://observatorio.ministeriodesarrollosocial.gob.cl/storage/docs/casen/2022/Resultados_Casen_Trabajo_Casen2022.xlsx), cuadros 16, 36 y 114 | 25-34: 77,1 %; 35-44: 75,8 %; 45-54: 75,8 %; 55-64: 66,7 % (sin cambios). Desocupación 25-64: 14 % a 16 % (alta, queda pendiente) | Nada todavía |
| Ocupación 65-69: 35,9 %; 70 y más: 12,4 % | ENE 2024, Reporte 38 del Observatorio del Envejecimiento UC (ver la primera ronda) | 65-69: 44,9 % → 41,9 %; 70-84: 17,4 % → 12,4 %; sin contrato entre los mayores que trabajan: ~20 % → ~45 % (70-84: 18 % → 46,5 %) | `evento.perder_trabajo` y `evento.despido_crisis` ya no se cortan a los 65: la ley no protege de un despido por la edad, y antes nadie con contrato perdía la pega después de los 65. `evento.pololito_vejez` 0,06 → 0,15 al año (estimación ajustada con el simulador para acercarse al 12,4 % y al 64 % sin contrato) |
| Casi ningún jubilado busca trabajo (desocupación de 65 y más: 4,6 %) | CASEN 2022 | Desocupación 70-84: 28 % → 13 % | Supuesto del simulador (no cambia el juego): quien juega empieza a buscar trabajo con 0,03 al año si ya cobra pensión, en vez de 0,2 (`a_pedido.por_ano` de `evento.busqueda.empezar`) |

El 12,4 % real es de 70 y más (con los de 85 y más, que casi no trabajan); el juego mide de 70 a 84, así que lo real en ese tramo es algo más alto. **Por verificar** con el cuadro de la ENE por tramos de cinco años (70-74, 75-79). Sigue pendiente: desocupación de 25 a 64 (el doble de la real), ocupación de 15 a 24 (alta: 21,7 % y 66,2 % contra 8,8 % y 41,7 %), informalidad de 45 a 64, muertes (en 200 vidas muere el 70 % antes de los 85) y pensiones.

### Cuarta ronda: el desempleo de 25 a 64 (N16, 2026-12-05)

| Dato real | Fuente | En el juego antes → ahora | Qué se ajustó |
|---|---|---|---|
| Desocupación 2022: 25-34, 8,8 %; 35-44, 6,6 %; 45-54, 6,4 %; 55-64, 6,2 % | CASEN 2022, cuadro 36 (ver la tercera ronda) | 25-34: 15,8 % → 9,2 %; 35-44: 14,3 % → 9,3 %; 45-54: 14,1 % → 7,4 %; 55-64: 14,6 % → 9,4 % | La llamada, la entrevista, la oferta, la contraoferta y elegir cómo buscar (`events/busqueda.json`) pasan con `"probabilidad_anual": 1`, la semana en que corresponden. Antes competían por `peso` con todos los momentos al azar (20 % por semana repartido entre todos) y cada paso podía esperar meses |
| Un desempleado demora en promedio 7,2 meses en encontrar trabajo; los mayores de 50, 11,3 meses | OCEC UDP con datos de la ENE (trimestre dic. 2025 - feb. 2026), en [Meganoticias (31-03-2026)](https://www.meganoticias.cl/nacional/518388-desempleo-chile-supera-medio-ano-busqueda-laboral-31-03-2026.html) | — | `busqueda_trabajo.edad_dificil` 55 → 50 y `factor_edad` 0,8 → 0,6 (7,2 / 11,3 ≈ 0,64) |
| La misma desocupación de 25 a 64 (28-12-2026) | CASEN 2022, cuadro 36 | 300 vidas hasta los 64: cerca de 12 % → 11,3 % (por tramos: 12,6 %, 9,8 %, 10,9 % y 12,1 %). Sigue sobre lo real: queda para la calibración final | `evento.<carrera>.primer_trabajo` pasa de `peso` 100 a `"probabilidad_anual": 1`: quien tiene título elegía su área compitiendo con los momentos al azar, y uno de cada siete desocupados todavía no empezaba a buscar |
| Lo que dependía de la búsqueda lenta | Estimaciones ajustadas con el simulador (200 vidas hasta los 65) | Ocupación 25-34: 76,6 % → 80,8 % (real 75 %); 35-44: 76,4 % → 74,6 % (79,1 %); 45-54: 76,5 % → 80,3 % (74,4 %); 55-64: 68,4 % → 71,4 % (61,3 %). Informales entre los que trabajan: 18-24 % → 14-21 % (real 23-38 %) | `evento.oferta_trabajo_informal` 0,8 → 0,99; `evento.dejar_de_buscar` 0,4 → 0,6; `evento.volver_a_buscar_trabajo` 0,25 → 0,15; `evento.cuidar_hijos_en_casa` 0,2 → 0,3 |
| Pasada la edad de jubilar casi nadie contrata con contrato: el 56 % a 64 % de los mayores de 65 que trabajan lo hace sin contrato | INE (ENE jul-sep 2026, 56 %), CASEN 2022 (64,4 %) | Con la búsqueda más rápida, de 65 a 69 trabajaba 45,7 %. Ahora: 65-69, 39,9 % (real 35,9 %); 70-84, 12,6 % (real 12,4 % de 70 y más); sin contrato de 70 a 84, 63,2 % (real 64,4 % de 65 y más) | `busqueda_trabajo.edad_muy_dificil` 65 con `factor_edad_muy_dificil` 0,3 (**estimación** ajustada con el simulador; no encontré una tasa de contratación por edad) y `evento.pololito_vejez` 0,15 → 0,12 |
| Desocupación de 20 a 24: 21,5 % (CASEN 2022); a los 25-29 trabaja cerca del 70 % | CASEN 2022, cuadros 16 y 36; Escuela de Gobierno UC (ver N7) | Con la búsqueda más rápida, a los 25 trabajaba 84 % (400 vidas). Ahora: a los 25, 74,5 %; desocupación de 20 a 24, 21,5 % | `evento.fin_contrato_joven` 0,14 → 0,45 al año: los jóvenes entran sobre todo con contratos cortos que se terminan. Desde el paso 1b (diciembre de 2026) ese dado ya no corre en Chile: lo reemplazan los contratos a plazo fijo con su fecha (ver "Contratos a plazo fijo") |

Sigue pendiente: ocupación de 55 a 64 (71 % contra 61 %) y de 20 a 24 (78 % contra 42 %), informalidad de 25 a 64 (14-21 % contra 23-38 %), desocupación de 65 y más (~11 % contra 4,6 %), muertes y pensiones.


### Quinta ronda: muertes y pensiones (N17, 2026-12-06)

| Dato real | Fuente | En el juego antes → ahora | Qué se ajustó |
|---|---|---|---|
| Llega vivo a los 85 el 57,3 % de las mujeres y el 40,9 % de los hombres (~49 % en total) | INE, tabla de mortalidad de 2024 (proyecciones base 2017), calculado con sus probabilidades | 33 % → 44,5 % (200 vidas hasta los 85; el azar mueve ~3 puntos) | `mortalidad` de `country.json`: la tabla de 2011 se cambió por la de 2024, edad por edad hasta los 95 |
| La tabla es el promedio de todos: sanos y enfermos | INE (la tabla mide a toda la población) | Antes la salud mala multiplicaba el riesgo encima de un promedio que ya la incluía, y la salud buena lo dejaba igual: el juego mataba de más | `MortalitySystem.HealthyRiskMultiplier` 0,8: con salud de 40 o más el riesgo es el 80 % de la tabla; con salud baja sube hasta 10 veces (**estimación**: en el simulador, cerca del 5 % de los mayores de 50 tiene salud bajo 40, y con 0,8 el promedio vuelve a la tabla). Un 1 en la tabla sigue siendo muerte segura |
| A los 60 una mujer vive en promedio 26,8 años más; a los 65 un hombre, 19,2 | INE, tabla de 2024 (esperanza de vida a esas edades) | Todos repartían el fondo en 22 años | `anos_de_pension_mujeres` 27 y `anos_de_pension_hombres` 19: con la misma plata ahorrada, la mujer recibe menos al mes, como en las AFP |
| Pensión de vejez mediana pagada con la propia plata: $117.226 mujeres y $220.385 hombres (abril 2025); con PGU y APS, mediana cerca de $353.000 y promedio $442.000 | Superintendencia de Pensiones (abril y diciembre 2025, citada por la prensa); Fundación SOL (diciembre 2025) | Mediana propia + PGU: $514.557 → $504.738 | Nada más por ahora. La diferencia sale de que en el juego se cotiza el 65 % de los meses entre los 18 y los 65 (real ~54 %), y de que los jubilados de hoy tuvieron más lagunas, retiraron fondos en la pandemia y no tienen la cotización del empleador de la reforma de 2025 (Ley 21.735), que sí tendrán quienes jubilen en el juego. **Por revisar** junto con la ocupación de 55 a 64 |

Sigue pendiente: ocupación de 55 a 64 (67 % contra 61 %) y de 20 a 24 (71 % contra 42 %), informalidad de 25 a 64, desocupación de 65 y más, y los meses cotizados (65 % contra 54 %).

### Sexta ronda: las mujeres cotizan menos (N18, 2026-12-06)

| Dato real | Fuente | En el juego antes → ahora | Qué se ajustó |
|---|---|---|---|
| Densidad de cotización desde la afiliación: mujeres 49,6 %, hombres 57,9 % (junio 2024); nuevas pensionadas 46 % y nuevos pensionados 65 % (marzo 2026) | Superintendencia de Pensiones, Informe de Género ([Hacienda](https://www.hacienda.cl/noticias-y-eventos/noticias/reforma-previsional-superintendencia-de-pensiones-presenta-datos-de-brecha-de)); análisis FEN U. de Chile (2026) | Meses cotizados de los 18 a los 65: mujeres 56 % y hombres 60 % → mujeres 55 % y hombres 65 % (400 vidas hasta los 66) | Lo de abajo. El simulador ahora separa la densidad por sexo |
| El 95 % de quienes están fuera de la fuerza de trabajo por razones familiares permanentes son mujeres (1.330.547 mujeres y 69.835 hombres, mar-may 2023) | ENE del INE, en el [informe de género de OCEC UDP](https://ocec.udp.cl/cms/wp-content/uploads/2023/07/Informe-UDP-Género-VF.pdf) | El momento de dejar la pega para cuidar a los hijos llegaba igual a todos (0,3 al año) | `evento.cuidar_hijos_en_casa`: `probabilidad_por` 0,57 al año para las mujeres y 0,03 para los hombres (19 a 1, el promedio sigue en 0,3). Decide el jugador: un hombre también puede quedarse. Decisión de Isaias (06-12-2026) |
| 7 de cada 10 personas cuidadoras de adultos con dependencia son mujeres | [ENDIDE 2022, informe de personas cuidadoras](https://observatorio.ministeriodesarrollosocial.gob.cl/storage/docs/endide/Informe_ENDIDE_PersonasCuidadoras.pdf) (Ministerio de Desarrollo Social) | El momento de dejar la pega para cuidar a la mamá o al papá llegaba igual a todos (0,3) | `evento.cuidar_familiar`: 0,42 al año las mujeres y 0,18 los hombres (7 a 3, promedio 0,3) |

Las mujeres del juego siguen cotizando algo más que las reales (55 % contra 46-50 %): cuántas eligen quedarse en casa depende de la personalidad (la tendencia del simulador), no del mundo. Sigue pendiente: ocupación de 55 a 64 (69 % contra 61 %), de 20 a 24, informalidad de 35 a 64 y desocupación de 65 y más.

### Séptima ronda: quién trabaja de 55 a 64, por sexo (N19, 2026-12-07)

| Dato real | Fuente | En el juego antes → ahora | Qué se ajustó |
|---|---|---|---|
| Tasa de ocupación de 55 a 64: 63,7 % (2025); mujeres 49,5 % (4.º trimestre 2025), hombres ~78 %. Mujeres de 25 a 54: 68,2 % (2024) | OCDE con datos de la ENE, series de [FRED](https://fred.stlouisfed.org/series/LREM55FECLM156N) (LREM55TTCLA156S, LREM55FECLQ156S, LREM25FECLA156S) | Hombres 55-64: 77,6 % (bien). Mujeres 55-64: 60,5 % → 58,7 %; mujeres 35-44: 74,6 % → 70,5 % (400 vidas hasta los 66) | El simulador separa la ocupación por sexo en cada tramo |
| El 55,7 % de las mujeres fuera de la fuerza de trabajo dice que es por responsabilidades familiares permanentes | ENE 2010-2025 del INE, en la [Radiografía Laboral de Sofofa (2025)](https://www.sofofa.cl/wp-content/uploads/2025/10/2025.08.10-Radiografia-Laboral-VF-diseno.pdf) | El momento de dejar el trabajo por los hijos solo llegaba a quien trabajaba y vivía en pareja | Dos momentos nuevos con la misma frecuencia por sexo que `evento.cuidar_hijos_en_casa` (0,57 al año mujeres, 0,03 hombres; ver N18): `evento.cuidar_hijos_sin_pareja` (quien cría sin pareja y trabaja) y `evento.dejar_de_buscar_por_hijos` (quien busca trabajo con hijos chicos). Decisión de Isaias (07-12-2026) |

Las mujeres del juego siguen trabajando de más (58,7 % contra 49,5 % de 55 a 64): cuántas eligen quedarse depende de la personalidad, y en el juego no hay brecha de sueldo entre mujeres y hombres (SP: 10,6 % en la remuneración imponible, 2024), que en la realidad empuja a que se quede en la casa quien gana menos. **Por revisar** en otra ronda.

## Buscar trabajo (N11, 2026-11-10)

El trabajo con contrato ya no llega solo: se busca (`economia.busqueda_trabajo` en `country.json`, eventos en `packs/base/events/busqueda.json`). Lo que sale de datos y lo que es estimación:

| Dato real | Fuente | Cómo se usa |
|---|---|---|
| Quienes buscan trabajo llevan en promedio unos 7 meses buscando | OCEC UDP, Informe 77 (2026), con datos de la ENE | Las probabilidades de entrevista se ajustaron para que encontrar trabajo tome ~5 meses (21 a 25 semanas en el simulador). El promedio de quienes *siguen* buscando es más largo que el de quienes ya encontraron, porque cuenta más a los que demoran |
| Los contactos personales pesan mucho en Chile: el 49 % de los jóvenes que trabajan consiguió su último trabajo por "contactos"; en las contrataciones, los portales son cerca del 39 % y las recomendaciones el 27 % | INJUV y Cadem, Sondeo 6 (2016); Randstad (citado por la prensa) | La forma "recomendación de un conocido" es la que más ayuda en la entrevista (`exito_extra` 0,2), pero exige una amistad o colega que te quiera (cariño 50 o más) |
| Existe la OMIL, oficina municipal de intermediación laboral | Municipalidades y SENCE | Forma `busqueda.forma.omil`, solo en Chile |
| Revisar el DICOM para contratar está prohibido desde 2012 | Ley 20.575 | Las deudas no cambian la probabilidad de entrevista |

Estimaciones por revisar: probabilidad de entrevista por semana (portales 0,08, a mano 0,045, contactos 0,08, OMIL 0,05), probabilidad base de quedar (0,35), lo que suma cada año de experiencia (5 %, hasta 50 % más), el título (20 % más), desde los 55 años (20 % menos), una cesantía de más de un año (30 % menos) y la fase del ciclo (`contratacion` 0,7 en recesión y 0,45 en crisis), y la negociación (40 % de que suban el sueldo 8 %, 10 % de que retiren la oferta). Sin título y con menos de 12 meses cotizados se entra con el sueldo mínimo.

## Noticias del mundo (`news/chile.json`, 2026-11-10)

Estimaciones de orden de magnitud, por afinar con datos:

- **Temblor fuerte sentido en Santiago** (`noticia.chile.temblor`, 0,6 al año): el Centro Sismológico Nacional registra cada año varios sismos de magnitud 5 o más en la zona central; se cuenta solo el que la gente comenta al otro día.
- **Terremoto en la zona central** (`noticia.chile.terremoto`, 0,04 al año, uno cada ~25 años): Santiago vivió los de 1985 (M7,8) y 2010 (M8,8).
- **Sistemas frontales en Santiago** (`noticia.chile.sistema_frontal`): entre mayo y agosto; en promedio 1 o 2 temporales fuertes por invierno (Dirección Meteorológica de Chile).
- **Cortes masivos de agua por turbiedad del Maipo** (`noticia.chile.corte_de_agua`): 2013, 2016 y 2017, con lluvias de verano en la cordillera.
- **Incendios forestales grandes** (`noticia.chile.incendios_forestales`): casi todos los veranos (diciembre a marzo); megaincendios en 2017, 2023 y 2024 (CONAF).
- **Olas de calor en Santiago** (`noticia.chile.ola_de_calor`): diciembre a febrero, casi todos los años.
- **Elecciones presidenciales**: cada 4 años en noviembre (`ley.elecciones_mes: 11`); voto obligatorio con multa de 0,5 a 1,5 UTM (Ley 21.524), aquí media UTM (~33.000 pesos).
- **Protestas masivas** (`noticia.chile.protestas`, 0,03 al año): como 2011 o 2019.

## El celular y el correo (N12, 2026-11-10)

El celular y el correo están en `packs/base` (`apps/`, `mail/`, `events/celular.json`); lo de Chile es el robo de celular (`evento.robo_celular`, que ahora se lleva el celular).

| Dato real | Fuente | Cómo se usa |
|---|---|---|
| La edad promedio del primer celular con internet bajó de 11 años (2016) a 8,9 años (2022); el 87 % de los niños de 9 a 17 años tiene celular propio | [Kids Online Chile 2022](https://uc.cl/noticias/revelan-principales-resultados-del-estudio-kids-online-en-chile/) (CEPPE UC, CIAE U. de Chile, MINEDUC y UNICEF); [UNICEF Chile](https://www.unicef.org/chile/comunicados-prensa/se-adelanta-los-89-anos-el-acceso-al-celular-con-internet-y-crece-su-uso-para) | `evento.celular.primero`: desde los 8 años, 0,45 al año (en promedio llega a los ~9,5 y casi todos lo tienen a los 12) |
| Otro estudio da 8,1 años para el primer smartphone | Radiografía Digital 2024, citada por [El Mostrador](https://www.elmostrador.cl/agenda-pais/agenda-digital/2024/04/03/nina-y-ninos-chilenos-reciben-a-los-8-anos-su-primer-telefono-movil/) | Confirma el rango de 8 a 9 años |
| Cada hora de uso del celular puede bajar las notas hasta tres décimas | Estudio citado por [BioBioChile](https://www.biobiochile.cl/noticias/ciencia-y-tecnologia/moviles-y-computacion/2018/04/06/alumnos-bajan-hasta-tres-decimas-sus-notas-por-cada-hora-de-uso-del-movil-segun-estudio.shtml) (2018) | `evento.celular.pantalla`: seguir mirando el celular de noche baja salud e inteligencia; con reglas de los papás pasa menos hasta los 15 |

Estimaciones por revisar: el precio de un celular (nuevo de gama media, medio sueldo mínimo; usado, 15 % del sueldo mínimo), la probabilidad de una estafa por correo (5 % al año, como máximo 3 en la vida) y lo que se pierde al caer (40 % del saldo; en Chile la Ley 21.234 obliga al banco a devolver en muchos fraudes, lo que todavía no está en el juego).

## Juzgados y vida civil (courts/, events/juzgado.json)

- Matrimonio y divorcio: Ley 19.947 de Matrimonio Civil (2004). Divorcio de común acuerdo con al menos 1 año de cese de convivencia y un acuerdo "completo y suficiente" (art. 55 inc. 1); unilateral con 3 años (art. 55 inc. 3). Compensación económica para el cónyuge que no pudo trabajar o trabajó menos por cuidar a los hijos o el hogar (art. 61). Se ve en el Juzgado de Familia (Ley 19.968): audiencia preparatoria y audiencia de juicio. La sentencia firme se subinscribe en el Registro Civil.
- Matrimonio entre personas del mismo sexo: Ley 21.400 (2021, vigente desde marzo de 2022). Edad mínima para casarse: 18 años (Ley 21.515, 2022).
- Acuerdo de Unión Civil: Ley 20.830 (2015). Termina por mutuo acuerdo o por voluntad de uno, por escritura pública o acta ante el Registro Civil, sin juicio (art. 26).
- Juicio ejecutivo de cobro: Código de Procedimiento Civil, arts. 434 y siguientes. El receptor judicial notifica y requiere de pago; hay 4 días hábiles para oponer excepciones (8 si se notificó en otra comuna del territorio), y si no se paga se embargan bienes y se rematan. Bienes inembargables (cama, ropa, útiles de trabajo, entre otros): art. 445. La defensa gratuita la da la Corporación de Asistencia Judicial.
- Plazos de cada etapa: estimaciones a partir de la duración típica de las causas (meses, no años); por calibrar.
- Costos de abogado de un divorcio de común acuerdo (~$450.000) y unilateral (~$600.000) y de una ceremonia sencilla con fiesta chica (~$350.000): estimaciones de precios publicados por estudios jurídicos y del arancel del Registro Civil; por calibrar.

## Hijos tras separarse y pensión de alimentos (events/alimentos.json)

Anotado de memoria y por verificar en [Ley Chile (BCN)](https://www.bcn.cl/leychile):

- Cuidado personal: Código Civil art. 225 (reformado por la Ley 20.680, 2013). Los papás que viven separados pueden acordar que los hijos vivan con uno o el cuidado compartido; si no hay acuerdo, decide el juez de familia por el interés superior del niño. El juego mira lo que el jugador construyó: si vive en una casa propia, su salud y su constancia (responsabilidad), y que no esté en el registro de deudores.
- Mediación previa obligatoria antes de demandar alimentos o cuidado personal: Ley 19.968 de Tribunales de Familia, art. 106. Es gratuita (Sistema Nacional de Mediación). Si no hay acuerdo, se emite un certificado de mediación frustrada y sigue el juicio (audiencia preparatoria, con alimentos provisorios e informe del consejo técnico, y audiencia de juicio).
- Monto de la pensión: Ley 14.908, art. 3. Se presume que quien debe pagar gana al menos un ingreso mínimo; la pensión mínima por un hijo es el 40 % de un ingreso mínimo remuneracional, y el 30 % por cada uno si son dos o más; no puede pasar del 50 % de sus ingresos. Lo que se fija por encima del mínimo (30 % del sueldo líquido por un hijo, 45 % por dos o más; 25 % y 40 % del sueldo bruto de la otra parte cuando el jugador la recibe) es una estimación por calibrar. Se reajusta según el IPC.
- Registro Nacional de Deudores de Pensiones de Alimentos: Ley 21.389 (2021). Se inscribe a quien debe 3 meses continuos o 5 discontinuos. Mientras está inscrito no puede sacar pasaporte ni renovar la licencia de conducir, y se le retiene la devolución de impuestos. La Ley 21.484 (2022, "responsabilidad parental y pago efectivo") permite al tribunal ordenar a los bancos retener los fondos de sus cuentas para pagar la deuda. En el juego: el tribunal liquida 3 meses de deuda, el banco retiene lo que hay en la cuenta cada 3 meses, la deuda crece 6 meses de pensión cada semestre sin pagar, y se sale al pagar todo.
- RIT: en los juzgados de familia, `C` para las causas contenciosas y `Z` para las de cumplimiento.
- Simplificación: la pensión dura mientras los hijos son menores de 18; la ley la extiende hasta los 21 (o 28 si estudian).

## Juzgado del Trabajo, posesión efectiva y Policía Local (events/trabajo_y_policia_local.json)

Anotado de memoria y por verificar en [Ley Chile (BCN)](https://www.bcn.cl/leychile) y la [Dirección del Trabajo](https://www.dt.gob.cl):

- Despido por necesidades de la empresa (Código del Trabajo, art. 161): indemnización por años de servicio de un sueldo por año, con tope de 11 años y de 90 UF de sueldo (art. 163 y 172), si el contrato duró al menos un año, y un mes de aviso si no se avisó con 30 días (art. 162). En el juego, 90 UF ≈ $3.500.000 de dinero de los paquetes, y los años se cuentan con decimales (la ley cuenta como año una fracción de más de seis meses).
- Despido injustificado (art. 168): el juez ordena pagar la indemnización con recargo: 30 % si se aplicó mal el art. 161 y 80 % si se invocó sin razón una causa del art. 160 (como el incumplimiento grave). La Defensoría Laboral (Oficinas de Defensa Laboral) es gratuita. Procedimiento de aplicación general: audiencia preparatoria con llamado a conciliación y audiencia de juicio; RIT con la letra O. En el juego, la empresa prueba la causa si el despido fue en una crisis (necesidades) o si el jugador tiene responsabilidad muy baja (disciplinario); la conciliación paga el 60 % (estimación).
- Quiebra del empleador: Ley 20.720 de liquidación. Las remuneraciones e indemnizaciones de los trabajadores son créditos de primera clase (Código Civil art. 2472), que se pagan antes que los demás. Que se pague el 60 % de lo verificado es una estimación.
- Posesión efectiva: Ley 19.903. La de una herencia sin testamento se pide en el Registro Civil; se publica en el Diario Oficial y se inscribe en el Registro Nacional de Posesiones Efectivas. Es gratis si la herencia vale hasta 15 UTA; el arancel (~1,8 UTM hasta 45 UTA y ~2,5 UTM sobre eso) es aproximado. Impuesto a la herencia (Ley 16.271): exento hasta 50 UTA por heredero; el juego cobra 1 % de lo que pasa del exento (el primer tramo), sin los tramos más altos.
- Juzgado de Policía Local (Ley 18.287): ve las faltas como ruidos molestos (ordenanzas municipales, en el juego 2 UTM) y beber alcohol en la vía pública (Ley 19.925, art. 26; en el juego 1 UTM). Si la multa no se paga, el juez puede cambiarla por reclusión nocturna (art. 23). UTM ≈ $68.000 de dinero de los paquetes.

## El curso del colegio (country.json: fin_ano_escolar, vacaciones_invierno, curso)

Anotado de memoria y por verificar en el [calendario escolar del Mineduc](https://www.mineduc.cl) y en las [estadísticas de la educación](https://centroestudios.mineduc.cl):

- Calendario escolar de la Región Metropolitana: las clases parten la primera semana de marzo (el juego usa el 4 de marzo), las vacaciones de invierno son dos semanas desde fines de junio (23 de junio al 4 de julio) y el año termina a mediados de diciembre (13 de diciembre). Cambian un poco cada año y por región.
- Alumnos por curso: el promedio en básica y media ronda los 30 a 33 (más en particulares subvencionados, menos en municipales); el juego usa 32. Con 10 compañeros el jugador tiene trato (nombre, cariño, momentos): una estimación de con cuántos se conversa de verdad, por calibrar.
- Profesores: cerca del 72 % de quienes hacen clases en el colegio son mujeres (más en básica, menos en media).
- Edad del curso: entra al mismo curso quien cumple 6 años antes del 31 de marzo, así que los compañeros nacen hasta 9 meses antes y unos 3 meses después que el jugador.
- Que la profe jefe cambie un año de cada tres, que siga contigo el 40 % del curso al pasar a media y que cada año alguien se cambie de colegio (30 %) son estimaciones por calibrar.

## Notas y pasar de curso (country.json: escala_notas, ramos, promocion)

Anotado de memoria y por verificar en [Ley Chile (BCN)](https://www.bcn.cl/leychile) y el [Mineduc](https://www.mineduc.cl):

- Escala de 1,0 a 7,0 con un decimal; se aprueba con 4,0.
- Promoción: Decreto 67 de 2018 (evaluación, calificación y promoción). Pasa de curso quien aprueba todos los ramos; con uno reprobado, si el promedio general es 4,5 o más; con dos reprobados, si es 5,0 o más. También pide 85 % de asistencia (el juego todavía no la cuenta) y el director puede decidir después de analizar cada caso.
- Ramos: bases curriculares de básica (Lenguaje y Comunicación hasta 6º, Lengua y Literatura en 7º y 8º, Inglés desde 5º), de 1º y 2º medio (Biología, Física y Química por separado) y el plan común de 3º y 4º medio desde 2020 (Educación Ciudadana, Filosofía y Ciencias para la Ciudadanía). Orientación y Religión no cuentan para pasar de curso. Los electivos de 3º y 4º medio todavía no están.
- 10 notas por ramo en un año es una estimación (de 4 a 6 por semestre). Que la nota dependa de la inteligencia, la constancia, el estudio del horario, el ánimo y la suerte, con un promedio cercano a 5,6, es una calibración del juego: el promedio de notas de enseñanza media en Chile ronda el 5,7.

## Aranceles y gratuidad (R5b)

- Arancel anual promedio de pregrado (estimaciones redondeadas de [mifuturo.cl](https://www.mifuturo.cl) y SIES 2024, por revisar por carrera): universidad ~$4.200.000, instituto profesional ~$2.000.000, CFT ~$1.700.000. En el juego, `servicio.arancel.pago_*` cobra 1/12 cada mes mientras estudia; matrícula anual ~$200.000 en marzo.
- Gratuidad (Ley 21.091): cubre arancel y matrícula durante la duración formal de la carrera. Si se pasa, el primer año extra paga la mitad del arancel regulado y después el arancel completo. En el juego cuenta los semestres cursados (`jugador.semestres_cursados`), no los aprobados. Solo cubre el primer título (por eso no se da a quien ya está titulado).


## Lo que decides tú en la pega (R6c): vacaciones, aumento y renuncia

Del [Código del Trabajo (BCN)](https://www.bcn.cl/leychile/navegar?idNorma=207436) y la [Dirección del Trabajo](https://www.dt.gob.cl):

- Feriado anual (art. 67): con más de un año de servicio, 15 días hábiles con remuneración íntegra. El sábado no cuenta como hábil para el feriado. En el juego se ganan mes a mes (1,25 días por mes) desde el primer mes, como el feriado proporcional.
- Feriado progresivo (art. 68): con 10 años de trabajo, para uno o más empleadores, un día más por cada 3 nuevos años trabajados; solo se pueden hacer valer hasta 10 años con empleadores anteriores. En el juego los años anteriores salen de los meses cotizados.
- Acumulación (art. 70): el feriado se puede acumular hasta por dos períodos consecutivos. En el juego, lo que pasa de dos años de días se pierde.
- Feriado proporcional (art. 73): si el contrato termina antes de tomar los días, se pagan. Los días hábiles se pagan como corridos (sumando sábados, domingos y feriados que caen entre medio); el juego usa 1,4 días pagados por día hábil (7 días corridos por cada 5 hábiles) y el sueldo diario = sueldo mensual / 30.
- Renuncia voluntaria (art. 159 n.º 2): con aviso al empleador con 30 días de anticipación, firmada ante un ministro de fe (inspector del trabajo, notario) o hoy por la plataforma de la DT. No da indemnización por años de servicio; sí se pagan los días trabajados y el feriado proporcional. Si el trabajador no avisa con 30 días, la ley no le impone una multa.
- Pedir aumento: la respuesta sigue la encuesta "Raise Anatomy" de [PayScale](https://www.payscale.com) (2018, unas 160 mil personas, EE. UU.): de quienes pidieron, el 39 % recibió lo que pidió, el 31 % recibió menos y el 30 % nada. No hay una encuesta igual de grande en Chile; el juego la usa como base y la mueve por desempeño, respeto del jefe y economía (calibración del juego).

## Futuros juntos (R6d): recomendar y vivir juntos

- Recomendar en tu pega ("pituto"): la probabilidad de que contraten a quien recomiendas es la misma que la de una entrevista que llega por contacto en `busqueda_trabajo` (35 % + 20 %).
- Subarrendar: el Código Civil (art. 1946) no permite al arrendatario subarrendar sin facultad expresa del dueño; la Ley 18.101 (art. 5) la da por implícita solo en contratos de plazo fijo de más de un año. Los contratos del juego son de 12 meses, así que hace falta permiso.
- Que a quien vive contigo no le alcance para el arriendo: 9 % al año, cerca de la tasa de desocupación del INE (alrededor de 8,5 % en 2024). Es una estimación: no es lo mismo quedar desocupado que no poder pagar.

## Ser socios (R6d2): negocios chicos

- Ganancia de cada socio: [Encuesta de Microemprendimiento del INE](https://www.ine.gob.cl/estadisticas/sociales/mercado-laboral/microemprendimiento). VI EME (2019): ganancia mensual promedio de los formales $1.115.856 y de los informales $277.668, con un sueldo mínimo de $301.000 ese año: 3,7 y 0,92 sueldos mínimos. VIII EME (2025): promedio $828.612 y el 76,9 % gana el promedio o menos (de ahí `variacion` 1,47).
- Cierre: cerca del 15,2 % de las microempresas cierra en su primer año (Ministerio de Economía, Boletín de Dinámica Empresarial 2005-2014). La supervivencia al quinto año ronda el 47 % (Banco Central, Demografía de Empresas): con 15,2 % el primer año, eso da cerca de 13,7 % por año después.
- Formal: la SpA se constituye gratis en el Registro de Empresas y Sociedades (Empresa en un Día, Ley 20.659) y después se da inicio de actividades en el SII.
- Que la ganancia dependa de la responsabilidad de los dos y de la economía, y que no dependa del aporte, son calibraciones del juego.

## Salud real, parte 1: Fonasa, isapres y lo que cuesta atenderse (S1, 2026-11-14)

Todos empiezan en Fonasa, como en la vida real (quien no firma con una isapre queda ahí). Al firmar su primer contrato, el jugador elige dónde cotiza su 7 %; después puede cambiarse. Datos en `economia.salud` de `country.json`, eventos en `events/salud.json`.

| Dato real | Fuente | Cómo se usa |
|---|---|---|
| Tramos de Fonasa por ingreso imponible: A sin ingresos; B hasta el ingreso mínimo ($539.000 en 2026); C hasta 1,46 veces el mínimo ($786.940); D sobre eso | [Superintendencia de Salud](https://www.superdesalud.gob.cl/preguntas-frecuentes/como-se-clasifican-los-beneficiarios-de-fonasa-segun-su-tramo/), [Meganoticias (jun. 2026)](https://www.meganoticias.cl/dato-util/524306-tramos-fonasa-clasificacion-beneficiarios-sueldo-cobertura-11-06-2026.html), [Pauta (abr. 2026)](https://www.pauta.cl/economia/2026/04/09/fonasa-actualiza-el-tramo-de-afiliados-segun-ingresos-y-cotizaciones-revisa-si-cambio-tu-clasificacion.html) | `tramos` con `hasta_sueldos_minimos` 1 y 1,46; `jugador.tramo_salud`. Cuenta el sueldo de un trabajo con cotizaciones (contrato u honorarios) o la pensión. Un trabajo informal no cotiza: tramo A. Falta: la regla de 3 o más cargas que baja de tramo, y que Fonasa pasa al tramo A tras 12 meses sin cotizar (Ley 21.674); aquí se mira el ingreso de hoy |
| Copago cero en la red pública (consultorio, SAPU, hospitales) para todos los tramos desde septiembre de 2022 | [BioBioChile (2022)](https://www.biobiochile.cl/noticias/nacional/chile/2022/07/27/amp/fin-del-copago-de-tramos-c-y-d-de-fonasa-que-significa-y-como-saber-en-que-grupo-estoy.shtml) | `atencion.chile.cesfam` y `atencion.chile.sapu` cuestan 0 y son `solo_publico` (atienden a inscritos en Fonasa) |
| La libre elección (bonos) es para los tramos B, C y D; el tramo A no puede comprar bonos. El bono vale 30 días | [ChileAtiende](https://www.chileatiende.gob.cl/fichas/9789-comprar-un-bono-de-fonasa), [Meganoticias](https://www.meganoticias.cl/dato-util/489995-bono-fonasa-cuanto-dura-vigencia-devolucion-vdsia-25-06-2025.html) | `bono_publico`; en el tramo A la consulta particular se paga entera |
| Copago del bono de una consulta médica general: $4.560 a $7.440 según el prestador | [BioBioChile (oct. 2024)](https://www.biobiochile.cl/noticias/servicios/toma-nota/2024/10/29/como-saber-cuanto-dinero-pagaras-exactamente-por-una-atencion-particular-con-convenio-fonasa-mle.shtml), con datos de Fonasa | `bono_publico` 7.440 (el más alto, porque es de 2024). Conviene cambiarlo por el arancel MLE 2026 de Fonasa (código 0101001) |
| Consulta de médico general particular: $25.000 a $40.000 en barrios como Puente Alto | [cuantomecuesta.com (mayo 2026)](https://cuantomecuesta.com/cl/medico-general/) | `precio` 32.500 (el medio). Es un sitio de precios, no una encuesta oficial |
| Consulta de urgencia en una clínica privada: $54.450 en día hábil | Arancel 2026 de la [Clínica Puerto Varas](https://www.clinicapv.cl/pdf/Arancel2026.pdf) | `atencion.chile.urgencia_clinica`. Es una clínica fuera de Santiago: por cambiar por un arancel de una clínica de Santiago. Con Fonasa no hay bono de urgencia en el juego: se paga entera |
| Precio de los planes de isapre: el plan mediano bajó de 3,38 a 2,80 UF entre enero de 2024 y junio de 2026; los más baratos parten cerca de 2 UF | [Radio Agricultura (sept. 2026), con datos de QuePlan](https://radioagricultura.cl/noticias/economia/isapres-bajan-precios-de-sus-nuevos-planes-opcion-mas-economica-parte-cerca-de-las-2-uf_20260909/) | `precio_base`: plan con red preferente 2,0 UF y plan de libre elección 2,80 UF, con la UF de mayo de 2026 ($40.307): 80.614 y 112.860 |
| Tabla de factores única (Circular IF N° 343, 2019; obligatoria por fallo de la Corte Suprema y la Ley 21.674): cotizante de 0 a 19 años 0,6; 20 a 24 0,9; 25 a 34 1,0; 35 a 44 1,3; 45 a 54 1,4; 55 a 64 2,0; 65 y más 2,4. No distingue por sexo | [Superintendencia de Salud](https://www.superdesalud.gob.cl/normativa/circular-if-n-343/), [Mala Espina (2024)](https://www.malaespinacheck.cl/pais/2024/05/18/que-es-la-tabla-unica-de-factores-de-las-isapres-y-como-funciona/) | `factores_edad`. El precio del plan es el precio base por el factor de la edad; `evento.chile.isapre_sube_por_edad` avisa al pasar de tramo (35, 45, 55, 65). Faltan los factores de las cargas (hijos, pareja) |
| Los afiliados a isapre cotizan en promedio 10,1 % de su sueldo (dic. 2025): pagan más que el 7 % legal | [Superintendencia de Salud, Análisis con perspectiva de género 2025](https://www.superdesalud.gob.cl/app/uploads/2026/07/4-1-7_analisis-de-isapre-con-perspectiva-de-genero-2025_final-2.pdf) | Si el plan cuesta más que el 7 %, el empleador descuenta la diferencia (`descuento.chile.salud_adicional`) |
| La cotización de salud rebaja el impuesto hasta el 7 % del tope imponible | Ley sobre Impuesto a la Renta, art. 42 N° 1 | La diferencia del plan rebaja el impuesto solo hasta el 7 % de 87,8 UF |
| Quien boletea honorarios cotiza salud sobre el 80 % de lo boleteado | Ley 21.133 | `cotizacion_honorarios` 0,056 (7 % del 80 %): a honorarios con isapre se paga aparte solo lo que el plan cuesta más que eso. Sin trabajo o informal, el plan se paga entero cada mes |
| Las isapres piden una declaración de salud y pueden negar el plan o excluir enfermedades preexistentes | DFL 1 de 2005 del Ministerio de Salud (ley de isapres), de memoria; por verificar el artículo | Con hipertensión, diabetes o cáncer, las opciones de isapre no aparecen |
| En Chile se va al médico menos de 3 veces al año por persona (2,87 consultas en 2022) | OCDE, Health Statistics (vía [Helgi Library](https://www.helgilibrary.com/indicators/doctors-consultations-per-capita/chile/)) | Enfermarse (gripe, estómago, garganta) 0,6 al año y una urgencia (caída, dolor fuerte, corte) 0,15 al año desde los 18. Son estimaciones: el resto de las consultas son controles y enfermedades crónicas, que llegan en las partes siguientes |

Estimaciones por revisar: la cobertura de cada plan en una atención (90 % en la red preferente y 70 % en libre elección: los planes combinan porcentajes con topes, y la [Superintendencia de Salud](https://www.superdesalud.gob.cl/tax-temas-de-orientacion/plan-de-salud-complementario-1963/) muestra ejemplos de ese tipo), y la recuperación de cada opción (consultar suma 3 o 4 de salud; quedarse en casa resta 2; aguantar una urgencia resta 5). Falta: los excedentes (cuando el 7 % pasa del precio del plan, la diferencia queda a favor del afiliado), la cotización de salud de los jubilados y las licencias médicas (parte 2).

### Ficha médica (D8-1a, 2026-11-29)

| Dato | Fuente | Dónde se usa |
|---|---|---|
| Remedios de la ficha: losartán 50 mg una vez al día (hipertensión) y metformina 850 mg dos veces al día (diabetes tipo 2) | Dosis de uso habitual en atención primaria, de memoria. Por verificar con las guías clínicas GES del Minsal (hipertensión arterial y diabetes mellitus tipo 2) | `packs/base/salud/ficha.json` (`remedio`) y sus textos |
| Riesgos por hábitos: la alimentación sale de la compra del súper que eligió el jugador (las opciones "justa" y "con antojos" ya bajan la salud en `country.json`), y la actividad física de si hizo deporte este mes o camina a sus cosas | Lo decide el jugador; no es un dato externo | `riesgos` de `packs/base/salud/ficha.json` |
| Alergias: el juego todavía no tiene alergias, así que la ficha dice "Ninguna conocida" | No se inventa una alergia | Ficha médica |

### Dónde atenderse y la salud de la comuna (D8-1b, 2026-11-30)

| Dato | Fuente | Dónde se usa |
|---|---|---|
| Consulta médica particular: entre $25.000 y $40.000 según el médico; con Fonasa en libre elección se paga el bono, $4.560 (nivel 1) a $7.440 (nivel 3) | Precios de consulta de medicina general en centros médicos de Santiago (cuantomecuesta.cl, 2024); valores del bono de consulta médica Fonasa MLE 2024 (BioBioChile) | `medicos` de `lugar.salud.chile.consulta` en `salud/lugares.json` |
| Consulta en el Cesfam: gratis con Fonasa, solo para quien está en la pública | Atención primaria gratuita para todos los tramos de Fonasa (ley 18.469 y copago cero de 2022, de memoria), ya en `atencion.chile.cesfam` | `lugar.salud.chile.cesfam` |
| Esperanza de vida al nacer por comuna: Las Condes 85,03 años (mujeres) y 79,54 (hombres); Maipú 80,52 y 75,57; Puente Alto 80,42 y 75,34 | Comisión Asesora Presidencial sobre el Sistema de Pensiones (2015), "Cálculo de Esperanza de Vida, Comunas Seleccionadas: Ejercicio Exploratorio" | `comunas` de `salud/lugares.json`, en la entrada de Salud |
| La Pintana: sin dato publicado por sexo (la Comisión solo dice que el total está bajo 77 años) | Misma fuente. La mediana de edad al morir (Unholster con datos del INE hasta 2017: mujeres 77, hombres 74) mide otra cosa y no se mezcla | La pantalla dice "Sin dato público para esta comuna" |

Estimaciones por revisar:
- La espera de una hora de morbilidad en el Cesfam: el juego da la hora para la semana siguiente (`espera_semanas: 1`). No encontré una cifra nacional de días de espera para la consulta de medicina general en atención primaria (las cifras públicas de la Subsecretaría de Redes son de especialidad: mediana de 255 días en 2024). La Encuesta Nacional de Salud de Ipsos 2025 pregunta por esa espera; falta sacar el número de su informe completo.
- La particular atiende la misma semana (`espera_semanas: 0`), según lo habitual en centros médicos privados de Santiago, de memoria.

## En qué anda la gente que nadie juega (`trabajo_de_la_gente`)

| Dato | Fuente | Uso |
|---|---|---|
| Tasa de ocupación y de desocupación por tramo de edad (15-19: 8,8 % y 39 %; 20-24: 41,7 % y 21,5 %; 25-34: 75 % y 8,8 %; 35-44: 79,1 % y 6,6 %; 45-54: 74,4 % y 6,4 %; 55-64: 61,3 % y 6,2 %; 65 y más: 19,4 % y 4,6 %) | CASEN 2022, Ministerio de Desarrollo Social y Familia, [Resultados Trabajo (cuadros 16 y 36)](https://observatorio.ministeriodesarrollosocial.gob.cl/storage/docs/casen/2022/Resultados_Casen_Trabajo_Casen2022.xlsx) | `edades`: quién trabaja, quién busca pega |
| Mujeres: 42 % de los ocupados (3.858.176 de 9.190.261) | CASEN 2022, Resultados Trabajo (cuadro 13) | `mujeres_ocupadas` (para cuando cada pega tenga su parte de mujeres) |
| Tasa neta de asistencia a la educación superior de 18 a 24 años: 41,1 % | CASEN 2022, [Resultados Educación (cuadro 86)](https://observatorio.ministeriodesarrollosocial.gob.cl/storage/docs/casen/2022/Educacion_Casen_2022.xlsx) | `estudia_superior` |
| Parte de los ocupados en cada pega del juego: maestro 5,12 % (CIUO 7111, 7112, 7114, 7115, 7119, 7122, 7123 y 9313); vendedor 4,04 % (5222 y 5223); contabilidad 1,22 % (2411 y 3313); garzón 0,70 % (5131); software 0,64 % (2511 a 2514 y 2519); psicología 0,50 % (2634) | CASEN 2022, [libro de códigos](https://observatorio.ministeriodesarrollosocial.gob.cl/storage/docs/casen/2022/Libro_de_codigos_Base_de_datos_Casen_2022(18marzo2024).xlsx), variable `oficio4_08`: casos de la muestra (85.670 ocupados), sin el factor de expansión | `pegas`. Son casos de la muestra y no personas expandidas: la parte real puede moverse unas décimas. Falta el reparto por sexo y edad de cada pega (está solo en la base completa; pendiente D4a3) |
| Edad legal para jubilarse: 60 mujeres, 65 hombres | DL 3.500 (ya en `leyes`) | Quien no trabaja ni busca desde esa edad sale "Jubilada" o "Jubilado" |

## PAES y admisión a la universidad (D5a5)

| Dato | Fuente | Uso |
|---|---|---|
| La PAES Regular se rinde a fines de noviembre o el 1-2 de diciembre; los puntajes salen la primera semana de enero, el mismo día que empieza la postulación (Admisión 2026: puntajes el 5 de enero, postulación del 5 al 8, matrícula del 20 al 29 de enero; PAES 2026: 30 de noviembre al 2 de diciembre) | [Mineduc](https://www.mineduc.cl/resultados-paes-regular-admision-2026-231-mil-personas-estan-habilitadas-para-postular-a-las-universidades-del-sistema-de-acceso-a-la-educacion-superior/), [El Mostrador](https://www.elmostrador.cl/datos-utiles/2026/11/19/paes-2026-cuando-se-rinde-la-prueba-y-cuales-son-las-fechas-clave-de-la-admision-2027/), [Pauta](https://www.pauta.cl/actualidad/2026/01/05/admision-paes-2026-comienza-el-proceso-de-postulacion-a-las-universidades-chilenas.html) | `evento.prueba_paes` el 30-11; resultados el 05-01 |
| Escala de 100 a 1.000 puntos para NEM, ranking y cada prueba; pruebas obligatorias Competencia Lectora y Matemática (M1) | DEMRE, de memoria | `admision.pruebas` |
| Para postular a las universidades del sistema se pide 458 puntos de promedio entre Competencia Lectora y Matemática M1 (o estar en el 10 % superior del ranking) | DEMRE, requisitos de la Admisión 2024 en adelante, de memoria: por verificar | `minimo_postulacion` 458. Falta la otra vía (10 % superior del ranking) |
| Para postular vale el mejor puntaje de cada prueba entre las rendiciones vigentes | DEMRE, de memoria: por verificar | El segundo intento guarda el mejor de cada prueba |
| Hay preuniversitarios pagados y preuniversitarios populares gratuitos hechos por voluntarios | Conocimiento general; [ejemplos de oferta de preuniversitarios](https://www.24horas.cl/publireportajes/cpech-el-preuniversitario-mas-completo-con-modalidades-presencial-y-online) | `servicio.preu.pagado` y `servicio.preu.popular` |

Estimaciones por revisar (no encontré la tabla oficial a mano):
- La conversión del promedio a NEM (lineal de 4,0 = 100 a 7,0 = 1.000) y el ranking (lineal desde el promedio del colegio, 5,6, hasta 1.000 con un 7,0). Las tablas reales del DEMRE cambian según el tipo de colegio y su historial.
- El puntaje de cada prueba: 500 para quien sabe lo típico de cuarto medio y 13 puntos por cada punto de dominio sobre o bajo eso, más 40 por punto de preparación y ±40 del día. Con eso, en vidas simuladas cerca de un cuarto queda bajo 458 (en la Admisión 2026 quedaron habilitados para postular unos 231 mil, según el Mineduc).
- Los cortes del juego son de una universidad típica del sistema, no de la Chile o la Católica (donde Psicología cortó en 864 en 2025, según [The Clinic](https://www.theclinic.cl/2025/01/21/a-que-postularon-las-carreras-con-mayor-demanda-y-con-puntajes-de-corte-mas-altos-en-la-universidad-de-chile-y-la-puc/)): Ingeniería Civil en Computación 700, Psicología 640, Contador Auditor 600. Las ponderaciones son típicas de esas carreras (ingeniería con mucha Matemática, Psicología con más Lectora), sin la prueba M2 ni la electiva de Ciencias o Historia, que el juego todavía no tiene.
- El preuniversitario pagado a $95.000 al mes: no encontré precios publicados de los preuniversitarios grandes.

## El mapa de tu barrio (D5c2)

| Dato | Fuente | Uso |
|---|---|---|
| Entrada general 2D de cine: unos $6.000 (con promociones desde $2.000 el Día del Cine y $3.000 a $3.700 con programas de socios) | [Meganoticias](https://www.meganoticias.cl/dato-util/433891-precio-entradas-al-cine-chile-seo.html), [Meganoticias, promociones 2026](https://www.meganoticias.cl/dato-util/511717-cine-entradas-descuentos-promociones-09-01-2026.html), [CNN Chile](https://www.cnnchile.com/cultura/dia-del-cine-2026-chile-revisa-fechas-y-precio-de-entradas/) | `accion.barrio.mall.cine` 6.000 |
| La fonda del 18: ramadas comunales en septiembre, por lo general de entrada liberada; se paga lo que se come | Conocimiento general | `lugar.chile.fonda` en septiembre; empanada y bebida a $6.000 (estimado) |

Estimaciones por revisar (no encontré precios publicados a mano): patio de comidas $7.000, pase diario de gimnasio $5.000, café $4.000, un picnic $4.000 y tomar algo en un bar $10.000 por persona.

## El banco y tu cuenta (D6-1b, `economia.bancos`)

Los tres bancos son nombres propios del juego que se inspiran en tipos reales de banco en Chile, sin copiar a ninguno.

| Dato | Fuente | Valor en el juego |
|---|---|---|
| La cuenta vista del banco estatal se abre con la cédula, desde los 18, sin pedir renta ni cobrar mantención (cobra por algunos giros y transferencias) | Conocimiento general (CuentaRUT de BancoEstado) | `banco.chile.nacional`: cuenta vista, mantención 0, sin requisitos. No se cobran comisiones por giro |
| Una cuenta corriente de banco grande pide contrato y una renta mínima, y cobra un plan mensual | Conocimiento general (planes de cuenta corriente de bancos grandes) | `banco.chile.pacifico`: renta líquida mínima $600.000 y mantención $7.900 al mes (estimados, **por verificar** con planes publicados) |
| Las cuentas digitales se abren desde el celular, desde los 18, sin costo de mantención | Conocimiento general (cuentas de bancos y billeteras digitales) | `banco.chile.tapp`: cuenta vista, mantención 0 |


### Licencias médicas (D8-2a, 2026-11-30)

| Dato | Fuente | Dónde se usa |
|---|---|---|
| El subsidio por incapacidad laboral se paga desde el día 1 si la licencia dura más de 10 días, y desde el día 4 si dura 10 o menos | SUSESO, Compendio de Normas sobre Licencias Médicas y Subsidios por Incapacidad Laboral; Dirección del Trabajo | `dias_sin_pago` y `hasta_dias_sin_pago` en `salud/licencias.json` |
| Requisitos: 6 meses de afiliación y 3 meses cotizados en los 6 anteriores; a honorarios, si cotizó en la Operación Renta (Ley 21.133, desde 2019); sin contrato ni cotizaciones no hay subsidio | SUSESO, Compendio (Libro III); ChileAtiende | `meses_cotizados: 3`. **Simplificación:** el juego mira solo los meses en su trabajo actual |
| Tasa de rechazo en primera instancia, 2024: isapres 23 %, Fonasa 6,5 % | SUSESO, "Evolución de Licencias Médicas Electrónicas 2023-2024" | `rechazo_privada: 0.23`, `rechazo_publica: 0.065` |
| La COMPIN revirtió el 65,8 % de las licencias que las isapres rechazaron en primera instancia (2023) | Cifras de la SUSESO citadas por la prensa (La Tercera, 2024) | `reclamo_gana: 0.658` |
| Plazo para reclamar: 15 días hábiles desde que recibes el rechazo (a la COMPIN si te rechaza la isapre; a la SUSESO si te rechaza la COMPIN) | ChileAtiende, ficha 682; Superintendencia de Salud | `reclamo_plazo_semanas: 3` |
| No te pueden despedir por necesidades de la empresa mientras estás con licencia | Código del Trabajo, art. 161 (inciso final) | Los momentos que te dejan sin trabajo no pasan mientras dura |
| El subsidio se calcula con tus remuneraciones imponibles de los meses anteriores, sin tus cotizaciones, y no paga impuesto | SUSESO, Compendio | **Simplificación:** el juego usa lo imponible de tu sueldo de hoy dividido en 30 |

Estimaciones por revisar:
- Cuánto se demora la revisión (`respuesta_semanas: 1`) y la respuesta del reclamo (`reclamo_respuesta_semanas: 4`): no encontré plazos promedio publicados.
- Ganar el reclamo con un informe de tu médico (`reclamo_gana_con_informe: 0.8`): estimación; la SUSESO no publica el resultado según los antecedentes. Para un rechazo de la COMPIN (que se reclama a la SUSESO) se usa la misma tasa que para la isapre.
- Los días de licencia por causa (cáncer con tratamiento 90, complicación de la diabetes 30) son estimaciones para que la licencia se note, como pidió Isaias.

### Accidentes y operación como causa de licencia (D8-2c, 2026-12-02)

| Dato | Fuente | Dónde se usa |
|---|---|---|
| El seguro de accidentes del trabajo y enfermedades profesionales lo paga entero el empleador a su mutual (o al ISL); cubre desde el primer día de contrato, también el accidente de trayecto (de la casa a la pega o de vuelta), paga el subsidio desde el primer día sin carencia y no lo revisa la COMPIN ni la isapre | Ley 16.744 (arts. 5, 7, 30 y 31); SUSESO; ChileAtiende | `jugador.dar_licencia_mutual`: autorizada al tiro, sin meses cotizados, sin los 3 días sin pago, la paga `pagador.mutual` |
| Tasa de accidentes del trabajo 2023: 2,6 por cada 100 trabajadores protegidos | SUSESO, Memoria anual / Informe anual de Estadísticas de Seguridad Social 2023 | `evento.chile.accidente.trabajo`: `probabilidad_anual: 0.026` |
| Días perdidos promedio por accidente del trabajo: 18,3 (SUSESO); 19,9 en las mutualidades (BCN) | SUSESO, Memoria anual 2023; Biblioteca del Congreso Nacional | 18 días de licencia |
| Accidentes de trayecto: cerca de 1 por cada 100 trabajadores protegidos al año | SUSESO, minuta de accidentabilidad | `evento.chile.accidente.trayecto`: `probabilidad_anual: 0.01` |
| Siniestros de tránsito 2023: 78.238, con 45.679 lesionados; con unos 19,6 millones de habitantes, 0,23 % de la gente se lesiona en el año | CONASET, estadísticas 2023; INE, proyección de población | `evento.chile.accidente.transito`: `probabilidad_anual: 0.0023` |
| Apendicitis: 206 egresos hospitalarios por cada 100.000 habitantes al año (2016) | Revista chilena de cirugía, "Apendicitis aguda: análisis descriptivo" (egresos DEIS) | `evento.salud.apendicitis`: `probabilidad_anual: 0.002`, una vez en la vida |

Estimaciones por revisar:
- Los días por accidente de trayecto (24) salen aproximados de la Memoria de la SUSESO; el choque de tránsito usa los mismos 24 días porque no encontré un promedio publicado.
- El reposo tras una apendicectomía (14 días, y 21 si esperaste y se complicó) es una estimación; no encontré una cifra pública chilena.
- El juego no separa mutual de ISL: dice "Mutual de Seguridad" para todos.

### Tu puntaje (D6-2a, `economia.bancos.puntaje`)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| En Chile los informes comerciales (Equifax, antes DICOM; Experian, antes Sinacofi) dan un puntaje de 1 a 999 | Conocimiento general (puntajes de riesgo de Equifax y Experian Chile) | El puntaje va de 1 a 999 |
| No publican los cortes ni la fórmula. Lo que más pesa es pagar a tiempo, cuánto debes, cuánto tiempo llevas con historia y si tienes deudas morosas publicadas | Conocimiento general (lo que explican los burós de crédito sobre su puntaje) | Los cuatro tramos (1-399 riesgo alto, 400-599 regular, 600-799 buen pagador, 800-999 excelente) y los puntos son **del juego**: parte en 500; +6 por mes seguido al día (hasta 36 meses); +15 por año con cuenta (hasta 10); -8 por cada punto porcentual de cuotas sobre el 25 % del sueldo; -80 por cada mes de atraso de la cuota más atrasada; en DICOM, como mucho 250. Sube como mucho 12 al mes y baja como mucho 60 (pagar bien se nota de a poco, atrasarse se nota al tiro) |
| Los bancos suelen no aprobar créditos cuando las cuotas pasan cerca de un cuarto a un tercio del sueldo líquido | Conocimiento general (carga financiera que miran los bancos) | `maximo_cuotas_sueldo`: 0,25. **Por verificar** |

### El crédito de consumo (D6-2b, `economia.bancos.consumo`)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Los créditos pagan el Impuesto de Timbres y Estampillas: 0,066 % por cada mes de plazo, con tope de 0,8 % | Ley de Timbres y Estampillas (DL 3.475), tasas vigentes desde 2016; de memoria, por verificar en el SII | `impuesto_por_mes` 0,00066 e `impuesto_maximo` 0,008, que se suman a lo que se debe |
| Antes de firmar, el banco entrega una hoja resumen con la cuota, el costo total y la CAE | Ley 20.555 (Sernac Financiero); de memoria | La simulación muestra la cuota, qué parte del sueldo se lleva y el total; en la mesa queda la hoja resumen sobre el pagaré (`escena.casa.hoja_credito`, con `jugador.credito_consumo`) |
| Los bancos piden liquidaciones o boletas, una antigüedad laboral y que la carga de deudas no pase una parte del sueldo | Conocimiento general (requisitos publicados por los bancos) | **Del juego**: contrato o boletas, 6 meses en la pega y como mucho el 25 % del sueldo líquido en cuotas (lo mismo que mira el puntaje). Puntaje mínimo: Banco Nacional 450, Tapp 500, Banco Pacífico 550. Tope: Nacional $15.000.000, Pacífico $40.000.000, Tapp $3.000.000 (el digital presta menos). El interés es el de `deuda.chile.consumo` (30 % al año) |
| Pagar antes un crédito de consumo: el banco puede cobrar hasta un mes de interés de lo que se adelanta; menos del 10 % de la deuda necesita su permiso | Ley 18.010 art. 10 y [CMF Educa](https://www.cmfchile.cl/educa/621/w3-article-27324.html), revisado el 2026-12-27. Normas más viejas hablan de 20 % y 25 %: por verificar en el texto vigente | `prepago`: `meses_interes` 1 y `minimo_parte` 0,1 |

### La línea de crédito (D6-2d)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| La línea de crédito viene con la cuenta corriente; las cuentas vista (como la CuentaRUT) no la tienen | Conocimiento general (productos de los bancos) | Solo Banco Pacífico (`linea_veces_sueldo` 1: cupo de un sueldo líquido). **Del juego**: el cupo sale del último sueldo y no se cierra al perder la pega. Reemplaza el `cupo_deficit` de $1.500.000 que antes tenía todo el mundo |
| Sin línea, las cuentas que no se pagan cobran interés por mora | Ley 19.496 y práctica de las empresas de servicios; de memoria | `recargo_atraso` 0,03: lo que falta se paga el mes siguiente con 3 % de recargo. Por verificar. Más adelante: corte de servicios |

### El ahorro (D6-3c, `economia.bancos.ahorro`)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Las cuentas de ahorro a plazo se reajustan por la UF (siguen a la inflación) y pagan un interés chico encima: en la banca, entre UF + 0,1 % y UF + 0,5 % al año | Comparadores tasas.cl y Rankia (cuentas de ahorro en UF), revisados en noviembre de 2026 | `ahorro.chile.cuenta`: inflación del país + 0,3 % al año. Se saca cuando quieras |
| El depósito a plazo a 30 días en pesos pagó en 2026 entre 0,31 % y 0,44 % al mes; el promedio de la banca cerca de 0,36 % (unos 4,4 % al año). La tasa queda fija hasta el vencimiento y no se puede sacar antes | Rankings de Chócale (enero a octubre de 2026) y tasas.cl (noviembre de 2026) | `ahorro.chile.deposito`: inflación del país al abrirlo + 1 % al año (con 3,4 % de inflación, 4,4 % al año), fija hasta que vence. Plazos de 30, 90 y 365 días. Si no pides sacarlo, se renueva solo con la tasa de ese día (como un depósito renovable) |
| Los fondos mutuos de renta fija de corto plazo rentaron cerca de 3,9 % en 12 meses (abril 2026), entre 0,3 % y 0,4 % al mes a mediados de año, ya descontada la comisión (cerca de 1 % al año); se rescatan en 1 o 2 días y su valor se mueve | Informe de BCI (abril 2026) y rankings con datos de la CMF (Rankia, marzo y junio de 2026) | `ahorro.chile.fondo`: inflación + 0,8 % al año, que cada mes se mueve hasta 5 puntos para arriba o para abajo (un mes malo puede bajar un poco). En una recesión o crisis baja una décima del golpe de los fondos de pensión (`parte_golpe` 0,1: −0,8 % en una recesión, −2 % en una crisis). **Por verificar** cuánto bajaron estos fondos en crisis pasadas |
| Para emergencias se recomienda juntar de 3 a 6 meses de sueldo | Conocimiento general (CMF Educa, educación financiera) | `meta.emergencia`: 3 sueldos líquidos |
| El pie de un crédito hipotecario es al menos el 10 % a 20 % del valor de la vivienda; un departamento de 2 dormitorios en Maipú cuesta cerca de 2.400 UF | Precio revisado el 2026-11-29: [Mitula](https://casas.mitula.cl/casas/departamentos-2-dormitorios-maipu) da en Maipú un precio medio de $1.769.275 por m², o sea cerca de $97.000.000 por un departamento de 55 m²; los avisos de 2 dormitorios van de unas UF 2.500 a UF 3.500 (por ejemplo UF 2.850 por 55 m² en Mitula y UF 3.250 por 48 m² en [Portal Inmobiliario](https://www.portalinmobiliario.com/sin-solicitud-visita/2-dormitorios/el-rosal-maipu-santiago-metropolitana)). Son precios de oferta, no de compraventas: el número calza | `meta.pie_casa`: $9.600.000 (el 10 % de $96.000.000), en dinero de los paquetes |
| Un viaje de una semana al sur con pasajes y alojamiento | Estimación revisada el 2026-11-29 para una persona: avión Santiago–Puerto Montt ida y vuelta con tasas y una maleta, unos $100.000 a $150.000 (JetSMART publica tramos desde $20.900 sin tasas ni equipaje, [ofertas](https://jetsmart.com/ofertas/es-cl/vuelos-a-puerto-montt)); 6 noches en un hostal u hotel sencillo a unos $45.000 a $55.000, unos $300.000; y comida y paseos a unos $25.000 al día, unos $175.000. Total cerca de $575.000 a $625.000. Es una suma de precios típicos, no un dato publicado | `meta.viaje`: $600.000 |
| Apartar del sueldo apenas llega | **Del juego** (lo eligió Isaias en los bocetos D6-3) | `apartar`: nada, 5 %, 10 % o 20 % del sueldo líquido, antes de los gastos del mes; si después de apartarlo la cuenta queda en rojo, ese mes no se aparta |

### Las tarjetas de crédito (D6-2c, `economia.bancos.tarjetas`)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Los bancos grandes dan tarjetas por niveles (clásica, gold, platinum, black) y cada una pide una renta líquida mínima: cerca de $400.000, $750.000, $900.000 y $1.600.000 | Requisitos publicados por Bci para sus tarjetas; de memoria, por verificar | `renta_minima` de cada tarjeta, en dinero de los paquetes (sube con los precios). Banco Pacífico da las cuatro, Banco Nacional la clásica y la gold, Tapp solo la clásica |
| El cupo lo pone el banco según la renta | Práctica bancaria | **Del juego**: el sueldo líquido por 1,5 (clásica), 2 (gold), 2,5 (platinum) o 3 (black), redondeado hacia abajo a $10.000. Puntaje mínimo 600 para todas (tramo "buen pagador", como en los bocetos aprobados) |
| Lo que se debe en la tarjeta es rotativo: se paga el total o el mínimo, y lo que queda cobra interés | Ley 20.555 (Sernac Financiero); de memoria | Queda en `deuda.chile.tarjeta` (40 % al año, mínimo 5 % desde $20.000). El estado de cuenta llega al empezar el mes: si pagas el total, no hay interés; si pagas el mínimo, lo demás queda debiendo con interés |
| Con PAT (pago automático con tarjeta) se pagan servicios, colegios, isapres y suscripciones; el súper se paga con tarjeta en la caja | Práctica comercial | `gastos`: súper, plan de salud, celular, internet, cuentas, transporte, gastos personales, jardín, colegio, preu y arancel. El arriendo no (en Chile casi siempre es transferencia) |

- **Caras de la gente (`rostros` en `country.json`, B8):** cuántas personas de cada cien tienen cada tono de piel (seis, de muy claro a muy oscuro), color de ojos (café oscuro, café claro, verdes, azules) y color de pelo (negro, castaño oscuro, castaño, rubio, colorín). Son estimaciones: no encontramos una encuesta chilena de color de ojos o de pelo. Se armaron con la mezcla mayoritaria mestiza y de origen europeo que describen los estudios genéticos (por ejemplo, el proyecto ChileGenómico) y conviene revisarlas. Miopía: 250 de cada mil adultos, también estimada (los estudios en Latinoamérica dan entre 20 % y 30 %). Solo sirven para quienes no tienen papás en el juego: todos los demás heredan su cara. Las reglas de herencia (`core/MistakesLife.Core/Life/FaceRules.cs`) son una versión simple de la real: de cada color se trae uno de la mamá y otro del papá, y se ve el más oscuro (así dos papás de ojos café pueden tener un hijo de ojos azules). La piel y la forma de la cara quedan cerca del promedio de los dos papás. Con un papá miope, el riesgo de miopía es cerca del doble, y con los dos, cerca del triple; esas cifras salen de estudios de familias y son aproximadas. Las canas salen entre los 35 y los 60 años, y la mitad de quienes tienen vista cansada (desde los 43 a 50) usa los lentes puestos. Las dos cosas son estimaciones.

## Dónde vives: comunas, viviendas y arriendo por aviso (D7a-1, 2026-11-29)

Avisos revisados el 2026-11-29. Son precios de oferta (lo que piden los avisos), no de contratos firmados, y las muestras de algunas comunas son chicas: conviene afinarlos con más avisos.

| Dato | Fuente | Dónde queda |
|---|---|---|
| Pieza en La Pintana: avisos de unos $250.000 (luz y agua aparte) y gente que busca pagando hasta $180.000; se usa $200.000 | [Yapo, piezas en La Pintana](https://www.yapo.cl/bienes-raices-alquiler-cuartos/region-metropolitana-la-pintana) (solo 4 avisos) | `vivienda.pieza` y `vivienda.pieza_en_casa` en `comuna.la_pintana`. En el juego la pieza trae las cuentas (`incluye_cuentas`), como en Puente Alto; por revisar |
| Casas de 2 a 3 dormitorios en La Pintana entre $300.000 y $550.000 (por ejemplo, 2D 45 m² a $400.000; 3D 75 m² a $550.000); depto en condominio a $350.000; depto interior de 1D a $250.000 | [Yapo](https://www.yapo.cl/bienes-raices-alquiler/region-metropolitana-la-pintana) y [Portal Inmobiliario](https://www.portalinmobiliario.com/arriendo/la-pintana-metropolitana/_HAS*ALARM_242085_PROPERTY*AGE_3a%C3%B1os-10a%C3%B1os) | `vivienda.casa_villa` $370.000, `vivienda.depto_block` $280.000, genéricas departamento $330.000 y casa $450.000 |
| Puente Alto: depto en block $330.000 y casa pareada de villa $450.000 | **Estimación**: entre lo que piden en La Pintana y el depto típico de Puente Alto ($420.000, ver arriba); por verificar con avisos de blocks y villas | `vivienda.depto_block` y `vivienda.casa_villa` en `comuna.puente_alto` |
| Depto de 2 dormitorios en Maipú: se usa $450.000 con gastos comunes de $60.000 | **Estimación** cercana a la venta (2.400 UF, ver "pie de la casa") y al depto genérico; por verificar con avisos de arriendo | `vivienda.depto_dos_dormitorios` y `vivienda.departamento` en `comuna.maipu` |
| Casas de 3 dormitorios en Maipú, la mayoría entre $550.000 y $850.000 (82 m² a $550.000, 95 m² a $680.000, 119 m² a $800.000); valor medio $700.000 | [Yapo](https://www.yapo.cl/bienes-raices-alquiler-casas/casa-en-arriendo-de-3-dorm-en-maipu/32799690), [Mitula](https://casas.mitula.cl/casas/arriendo-casas-3-dormitorios-maipu) y [Portal Inmobiliario](https://www.portalinmobiliario.com/3-dormitorios/maipu-metropolitana/_HAS*ALARM_242085_PROFESSIONAL*USE*ALLOWED_242085) | `vivienda.casa_pareada` $580.000 y `vivienda.casa_patio` $700.000 |
| Deptos de 3 dormitorios en Las Condes entre $900.000 y $1.400.000 (80 a 125 m²), gastos comunes de $200.000 a $450.000 | [Portal Inmobiliario](https://www.portalinmobiliario.com/arriendo/profesional/con-solicitud-visita/3-dormitorios/las-condes-metropolitana) y avisos de [Yapo](https://www.yapo.cl/bienes-raices-alquiler-apartamentos/arriendo-3d-2b-las-condes/32501282) | `vivienda.depto_conserje` $1.100.000 con gastos comunes de $250.000 |
| Casas de 4 a 5 dormitorios con piscina en Las Condes entre UF 50 y UF 100 al mes (por ejemplo, 5D 4B a $2.950.000 y 4D en San Carlos de Apoquindo a $2.900.000); una casa de 4D en condominio, UF 99 | [Yapo](https://www.yapo.cl/bienes-raices-alquiler-casas/hermosa-casa-san-carlos-de-apoquindo-5d-4b-piscina/32795432) y [Portal Inmobiliario](https://www.portalinmobiliario.com/arriendo/mas-de-4-dormitorios/las-condes-metropolitana/_ITEM*CONDITION_2230581) | `vivienda.casa_condominio` $2.200.000 con gastos comunes de $150.000 (estimados) y `vivienda.casa_piscina` $3.000.000 |
| Genéricas en Las Condes (pieza $400.000, depto $850.000, casa $2.000.000) y en Maipú (pieza $280.000) | **Estimación** a partir de lo anterior | `arriendos` de cada comuna. Las usan los eventos que arriendan sin aviso |
| Tamaños de las 9 viviendas (12 a 300 m²) | Los avisos de arriba y los bocetos aprobados por Isaias el 28-11-2026 | `m2`, `dormitorios`, `banos` y `pisos_edificio` |
| Por corredora: contrato o boletas con varios meses, ganar unas 3 veces el arriendo en líquido, no estar en DICOM, un mes de garantía, el primer mes por adelantado y una comisión de medio mes más IVA (19 %); el dueño directo pide menos papeles | Práctica habitual del mercado chileno de arriendo, de memoria; por verificar con corredoras | `economia.vivienda.arrendar`: `renta_veces` 3, `meses_trabajo` 3, `meses_adelantado` 1, `comision_corredora` 0,5, `impuesto_comision` 0,19. **Del juego**: `renta_veces_dueno` 2, que el dueño no revise DICOM, `avisos_corredora` 0,6, 3 avisos por vivienda y precios hasta 10 % arriba o abajo del típico |
| Irte antes de que termine el contrato te hace perder la garantía | Cláusula habitual de los contratos de arriendo; de memoria | `ListingRules.Rent`: si el contrato anterior tiene meses, no se devuelve su garantía |
| Ingreso autónomo promedio mensual del hogar por decil (Casen 2024, pesos de noviembre de 2024): I $93.302, II $434.724, III $637.158, IV $836.204, V $1.035.180, VI $1.253.610, VII $1.371.133, VIII $1.765.693, IX $2.436.333, X $4.717.868 | [Ministerio de Desarrollo Social, Resultados ingresos Casen 2024](https://observatorio.ministeriodesarrollosocial.gob.cl/storage/docs/casen/2024/Resultados_ingresos_Casen_2024.pdf) | `ingreso_hogar_deciles`: lo que gana el hogar de tu aval según su nivel del hogar (de 0 a 9 es el decil I, de 90 a 100 el X). **Del juego**: que acepte con 60 de cariño |
| Quienes viven en Puente Alto o San Bernardo viajan algo más de una hora al trabajo en promedio; el promedio de Santiago es unos 50 minutos, y es mucho menor en quienes viven en el eje Santiago-Providencia-Las Condes, donde está la mayoría de los trabajos | [Infraestructura Pública, Casen 2017](https://www.infraestructurapublica.cl/casen-2017-muestra-fuerte-diferencia-tiempos-traslado-santiaguinos-segun-tipo-trabajo/) y [CEP, "Movilidad urbana: Santiago no es Chile"](https://static.cepchile.cl/uploads/cepchile/2022/09/dpp_029_abril2018_srazmilic.pdf) | `traslado_minutos`: Puente Alto 65, La Pintana 75, Maipú 50, Las Condes 25 (las tres últimas, **estimadas**). **Del juego** (acuerdo con Isaias del 28-11-2026): `tardes_traslado` 2, 2, 1 y 0 tardes libres al mes, solo para quien trabaja o estudia una carrera |
| Población de las comunas (Censo 2024): Puente Alto 568.086, Maipú 503.635, Las Condes 296.134, La Pintana 175.421 | Censo 2024, INE, vía [Emol](https://www.emol.com/noticias/Nacional/2025/03/28/1161836/censo-2024-comunas-mas-menos.html) y [La Tercera](https://www.latercera.com/que-pasa/noticia/maipu-y-valparaiso-las-comunas-que-mas-habitantes-perdieron-y-lampa-y-san-miguel-las-que-mas-ganaron-segun-censo/) (Maipú); Las Condes y La Pintana tomadas de tablas de prensa que citan al INE, por confirmar en censo2024.ine.gob.cl | `peso_nacimiento` de cada comuna, en miles (568, 504, 296, 175): desde D7a-5a se nace en las 4 comunas en proporción a su gente. Rangos de `nivel_hogar` **estimados** |

## Comprar casa: avisos de venta y crédito hipotecario (D7b-1a, 2026-11-30)

| Dato | Fuente | Dónde queda |
|---|---|---|
| Valor de la UF a mediados de noviembre de 2026: cerca de $41.340 | [El Mostrador, 19-11-2026](https://www.elmostrador.cl/datos-utiles/2026/11/19/del-metro-a-885-000-al-metro-a-41-millones-la-brecha-del-precio-de-la-vivienda-en-santiago/) | `economia.vivienda.comprar.valor_unidad` |
| Precio por metro cuadrado de departamentos: La Pintana 21,4 UF (el más bajo de Santiago, compraventas inscritas en el SII entre abril de 2025 y marzo de 2026); Puente Alto 35 UF; Maipú 43 UF; Las Condes 93,2 UF | La Pintana: análisis de 93.200 compraventas del SII en [El Mostrador](https://www.elmostrador.cl/datos-utiles/2026/11/19/del-metro-a-885-000-al-metro-a-41-millones-la-brecha-del-precio-de-la-vivienda-en-santiago/). Puente Alto y Maipú: [UFHouse](https://ufhouse.com/blog/precio-metro-cuadrado-santiago-2026/) (2026). Las Condes: [VALORTOTAL](https://valortotal.cl/valor-metro-cuadrado) (agosto 2025 a julio 2026) | `ventas` de cada comuna: los metros de cada vivienda por el precio de su comuna (depto en block 45 m², depto de 2 dormitorios 55 m², pareada 75 m², casa con patio 100 m², depto con conserje 100 m², casa en condominio 180 m², casa con piscina 300 m²) |
| Casas en La Pintana: avisos entre UF 1.595 y UF 1.875 (por ejemplo, 2 dormitorios en 92 m² de terreno a UF 1.595) | [Yapo](https://www.yapo.cl/bienes-raices-venta-de-propiedades-casas/2-dorm-en-la-pintana-excelente-conectividad/32742642) y [Trovit](https://casas.trovit.cl/vende-casa-pintana/2), 2026 | `vivienda.casa_villa` UF 1.650 en La Pintana. Las casas traen terreno: valen más que 55 m² por el precio del depto |
| Casa pareada de villa en Puente Alto: UF 2.200 | **Estimación**: los 55 m² por 35 UF dan UF 1.925, más el terreno, como en La Pintana; por verificar con avisos de villas | `vivienda.casa_villa` en `comuna.puente_alto` |
| Casas en Las Condes: avisos desde UF 9.900 (4 dormitorios) hasta UF 29.000 (5 dormitorios, 922 m² de terreno); una casa con piscina en UF 17.000 | Avisos de [Yapo](https://www.yapo.cl/bienes-raices-venta-de-propiedades-casas/casa-en-venta-en-las-condes/32203200), 2026 | Casa en condominio UF 16.800 y casa con piscina UF 28.000 (180 y 300 m² por 93,2 UF) calzan con los avisos |
| Crédito hipotecario: los bancos financian hasta el 80 % (pie desde 20 %), tasa en UF cerca de 4,1 % al año, plazos de 15 a 30 años, y piden que el dividendo no pase de cerca del 25 % del sueldo líquido | Tasas del Banco Central vía [Emol](https://www.emol.com/noticias/Economia/2026/07/07/1204934/tasa-creditos-hipotecarios.html); pie y requisitos en [BCI](https://www.bci.cl/personas/con-letra-grande/post/como-comprar-una-casa-en-chile) | `pie_minimo` 0,2, `tasa_anual` 0,041, `plazos_anos`, `maximo_dividendo_sueldo` 0,25 |
| Seguros de desgravamen e incendio: unos UF 0,9 al mes en un crédito de UF 2.240 | **Estimación** de los bocetos; por verificar con una simulación de banco | `seguros_mes` 0,0004 de lo prestado |
| Un año en el mismo trabajo con contrato | Requisito habitual de los bancos para trabajadores dependientes; **varía por banco** (algunos piden 6 meses) | `meses_trabajo` 12 |
| Gastos de compra (notaría, Conservador de Bienes Raíces, tasación, estudio de títulos): cerca de 2 % a 3 % del precio | Guías de compra de vivienda de los bancos ([BCI](https://www.bci.cl/personas/con-letra-grande/post/como-comprar-una-casa-en-chile)) | `gastos_compra` 0,025 |

## Comprar casa: ir a ver la casa y ofrecer menos (D7b-1b, 2026-11-30)

| Dato | Fuente | Dónde queda |
|---|---|---|
| Las casas usadas se negocian (las nuevas de inmobiliaria casi no): se ofrece menos comparando con el precio por metro cuadrado de la comuna, y quien pide caro tiene más margen | Guías de compra de [Portal Innova](https://portalinnova.cl/como-negociar-el-precio-de-una-propiedad-en-chile/) y [RE/MAX First](https://www.remax-first.cl/?p=2167) | `acepta_por_sobreprecio` 3: el dueño acepta más si su precio está sobre el típico de la comuna |
| Ofrecer un 5 % menos | **Estimación**: las guías no dan un porcentaje; por verificar con corredores | `rebaja_oferta` 0,05 |
| El dueño acepta 4 de cada 10 ofertas si pide el precio típico | **Del juego**: se calibra después con el simulador | `acepta_oferta` 0,4 |
| La visita queda para la semana siguiente y el dueño contesta en 1 o 2 semanas | **Del juego**, cercano a lo habitual (una visita se coordina en días; la respuesta a una oferta, en días) | `semanas_visita` 1, `semanas_respuesta_oferta` 2 |

## Comprar casa: ¿cómo la pagas? y la preaprobación (D7b-1c, 2026-11-30)

| Dato | Fuente | Dónde queda |
|---|---|---|
| Tasa promedio de los créditos hipotecarios en UF: cerca de 4,1 % al año | Banco Central vía [Emol](https://www.emol.com/noticias/Economia/2026/07/07/1204934/tasa-creditos-hipotecarios.html) (ya usada en D7b-1a) | Banco Nacional 4,3 % y Banco Pacífico 4,0 %: **estimación** alrededor del promedio (el banco estatal presta a más gente y cobra algo más; el grande, al revés). Por verificar con simulaciones de cada banco |
| Los bancos revisan deudas morosas (DICOM), contrato y antigüedad, historial de pagos, pie y que el dividendo quepa en el sueldo, y la preaprobación demora días | Requisitos de compra de [BCI](https://www.bci.cl/personas/con-letra-grande/post/como-comprar-una-casa-en-chile) | `MortgageRules.Evaluate` y `semanas_respuesta` 2 |
| Puntaje mínimo 450 y 550, y que el banco grande pide contrato | Los mismos que ya usan los créditos de consumo de cada banco (D6) | `puntaje_minimo`, `pide_contrato` |
| FOGAES: el Estado garantiza parte del crédito y se puede comprar con 10 % de pie, solo viviendas **nuevas** de hasta UF 6.000, con rebaja de tasa; vigente hasta el 31-05-2028 o 80 mil cupos | [Minvu](https://www.minvu.gob.cl/fogaes/) y [Ex-Ante](https://www.ex-ante.cl/?p=379938) | Todavía no está en el juego: los avisos de Mi Techo son casas usadas. Va con las salidas si falta pie |

## Si no alcanza el pie (D7b-1c2, 2026-12-01)

| Dato | Fuente | Dónde queda |
|---|---|---|
| El FOGAES ampliado (promulgado en agosto de 2026) sigue siendo **solo para viviendas nuevas** en primera venta hasta UF 6.000; el Minvu dijo en junio de 2026 que evaluaría usadas, sin decisión | [T13](https://www.t13.cl/noticia/te-puede-servir/para-viviendas-hasta-6000-uf-como-funciona-fogaes-ampliado-desde-cuando-estara-26-8-2026), [BioBio](https://www.biobiochile.cl/noticias/servicios/beneficios/2026/08/26/gobierno-promulga-ampliacion-del-fogaes-valor-de-viviendas-podra-ser-de-hasta-6-000-uf.shtml) y [BancoEstado](https://www.bancoestado.cl/content/bancoestado-public/cl/es/home/campanas-bancoestado---bancoestado-personas/2025/garantia-estatal-fogaes-vivienda---bancoestado-personas.html) | No entra todavía: Mi Techo solo vende usadas. Va cuando la app tenga proyectos nuevos |
| Pedirle ayuda a un familiar es una de las formas en que la gente piensa juntar el pie (cerca de 18 % en la encuesta Chile Nos Habla de la USS) | [CIPER](https://www.ciperchile.cl/2024/12/05/financierizacion-y-deficit-habitacional-en-chile-es-hora-de-cuestionar-el-20-de-pie-que-se-exige-para-comprar-una-vivienda/) | Es una salida del juego, no algo seguro: depende de tu familia |
| Cuánto pedir lo eliges tú (todo lo que falta, la mitad o un cuarto). Le alcanza hasta 4 sueldos suyos (o 4 sueldos medianos si está jubilado), la mitad si te quiere pero no tanto, nada con poco cariño o sin pega | **Sin fuente**: no encontré una cifra pública de cuánto ayudan las familias (la Encuesta Financiera de Hogares del Banco Central no se pudo abrir). Isaias eligió el 01-12-2026 que el jugador decida cuánto pedir y que el tope quede como estimación | `ayuda_pie` en `country.json`. Por verificar con la Encuesta Financiera de Hogares |

## Roomies que conoces (D7a-2, 2026-11-29)

| Dato | Fuente | Dónde queda |
|---|---|---|
| Ingreso mediano mensual de los ocupados en 2024: $611.162 (la mitad gana eso o menos; el promedio es $897.019) | [INE, Encuesta Suplementaria de Ingresos 2024](https://www.ine.gob.cl/sala-de-prensa/prensa/general/noticia/2025/08/11/la-mitad-de-las-personas-ocupadas-en-chile-percibieron-ingresos-menores-o-iguales-a-$611.162-en-2024) | `ingreso_ocupado_mediano`: lo que se cuenta para un roomie que trabaja en algo que el juego todavía no tiene (los que tienen una pega del juego cuentan su liquidación) |
| Al arrendar entre varios, la corredora suma los sueldos de quienes firman, revisa a cada uno en DICOM y cada uno pone su parte de la entrada | Práctica habitual del mercado chileno (codeudores o arrendatarios solidarios); de memoria, por verificar con corredoras | `ListingRules.Check` y `ListingRules.Rent` con roomies |
| Hasta 3 roomies, una pieza para cada uno | Acuerdo con Isaias del 28-11-2026 ("vivir hasta con tres personas") | `roomies_max` 3 y `dormitorios` de cada vivienda |
| Alguien acepta ser tu roomie si te tiene 50 de cariño o más y su parte no pasa de la mitad de lo que gana (la misma regla que el dueño directo, renta 2 veces) | **Del juego** | `carino_roomie` 50 y `renta_veces_dueno` |

## Roomies desconocidos por aviso (D7a-2b, 2026-11-29)

| Dato | Fuente | Dónde queda |
|---|---|---|
| El 25,2 % de los adultos tiene deudas morosas (primer trimestre de 2026) | [Informe de deuda morosa USS-Equifax, primer trimestre 2026](https://assets.equifax.com/marketing/chile/assets/informe_deuda_morosa_primer_trimestre_2026.pdf) | `morosidad` 0,252: así de seguido viene en DICOM quien responde tu aviso. Si arriendas por corredora con esa persona, la corredora lo ve |
| Quien responde tu aviso trabaja, estudia o busca pega como la gente de su edad en Chile | Los mismos datos de `trabajo_de_la_gente` (INE) | `FamilyFactory.CreateRoommateApplicant` |
| Te escriben 3 personas a las 2 semanas de publicar | **Del juego** | `respuestas_aviso_roomie` 3 y `semanas_aviso_roomie` 2 |
| Que no pague su parte, el ruido, que se vaya antes y que caiga bien: según su personalidad (responsabilidad, extraversión, amabilidad) y si está en DICOM | **Del juego**: las probabilidades al año (35 %, 50 %, 20 % y 40 %) se calibran con el simulador | `packs/base/events/roomies.json` |

## Ficha de las comunas: delitos, colegios y consultorios (D7a-5b, 2026-11-29)

Leídos con búsqueda web el 2026-11-29 (el sitio de la BCN no deja leer sus páginas de forma automática): conviene confirmarlos abriendo cada reporte.

| Dato | Fuente | Dónde se usa |
|---|---|---|
| Denuncias de delitos de mayor connotación social por 100 mil habitantes, año 2023: Puente Alto 1.611,9; La Pintana 1.636,8; Maipú 1.815,8; Las Condes 1.550,5 | BCN, Reportes Distritales 2024, tabla 7.1 (datos de la Subsecretaría de Prevención del Delito y proyecciones INE): [distrito 12](https://www.bcn.cl/siit/reportesdistritales/reporte_final.html?anno=2024&distrito=12) (Puente Alto y La Pintana), [distrito 8](https://www.bcn.cl/siit/reportesdistritales/reporte_final.html?anno=2024&distrito=8) (Maipú), [distrito 11](https://www.bcn.cl/siit/reportesdistritales/reporte_final.html?anno=2024&distrito=11) (Las Condes) | `ficha.denuncias_100mil` de cada comuna. Son denuncias hechas por la gente, sin las detenciones en flagrancia. Los reportes comunales de la BCN traen otra serie para las mismas comunas (por ejemplo Puente Alto 1.159,3): no mezclar series |
| Colegios por dependencia, año 2024: Puente Alto 28 municipales, 160 subvencionados, 8 pagados (196); La Pintana 13, 56, 0 (69); Maipú 25, 157, 12 (194); Las Condes 7, 11, 41 (59) | BCN, Reportes comunales 2025 ([Puente Alto](https://www.bcn.cl/siit/reportescomunales/comunas_v.html?anno=2025&idcom=13201), [La Pintana](https://www.bcn.cl/siit/reportescomunales/comunas_v.html?anno=2025&idcom=13112), [Maipú](https://www.bcn.cl/siit/reportescomunales/comunas_v.html?anno=2025&idcom=13119), [Las Condes](https://www.bcn.cl/siit/reportescomunales/comunas_v.html?anno=2025&idcom=13114)), datos Mineduc | `ficha.colegios_*`. Los pagados salen de restar al total los municipales y subvencionados |
| CESFAM (consultorios): Puente Alto 10, La Pintana 7, Maipú 8, Las Condes 2 | BCN, Reportes comunales 2024 (versión del 12-01-2024), datos Minsal | `ficha.consultorios`, con año 2024 |
| Áreas verdes por habitante | **No se usa todavía**: las cifras que se encontraron son de años y métodos distintos (La Pintana 1,4 y Puente Alto 1,7 m² según SIEDU citado por País Circular; Maipú 3,5 y Las Condes 9,7 según MMA 2016) y no se pueden comparar entre sí | Pendiente de una sola fuente para las 4 comunas (SIEDU del INE) |

## La bolsa: Mercado (D9c parte 1, 2026-12-03)

Las empresas son inventadas, con los rubros de la Bolsa de Santiago. Los números de cada empresa (precio, beta, volatilidad, dividendo) son **estimaciones** parecidas a las de su rubro, no de una empresa real.

| Dato | Fuente | Dónde queda |
|---|---|---|
| Remate de 9:30 a 16:00, hasta las 17:00 en verano | DCV (2014) y Rankia; conviene revisar el horario vigente de la Bolsa de Santiago | `abre_minuto`, `cierra_minuto`, `cierra_minuto_verano`, `meses_verano` |
| 18 años para abrir una cuenta en una corredora | Mayoría de edad para firmar un contrato (Código Civil) | `edad_minima` |
| La corredora cobra comisión más IVA (19 %) | [CMF Educa](https://www.cmfchile.cl/educa/); **el 0,5 % es una estimación**: cada corredora tiene su tarifario | `comision` 0.005, `iva_comision` 0.19 |
| Impuesto único del 10 % a la ganancia al vender acciones con presencia bursátil | Ley 21.420 (2022), artículo 107 de la Ley de la Renta | `impuesto_unico_bolsa` 0.1 en `declaracion_anual`. El dólar no lo paga en el juego (simplificación) |
| Las sociedades anónimas abiertas reparten al menos el 30 % de sus utilidades al año | Ley 18.046, artículo 79 | El correo del dividendo |
| La junta ordinaria es dentro de los cuatro meses después del balance; el dividendo se paga después | Ley 18.046, artículo 56 | `semana_dividendo` 19 (mediados de mayo) |
| La bolsa cayó más de 14 % en un día (16-03-2020) | Emol | `caida_al_entrar` 0.14 de la crisis |
| La bolsa chilena ganó en promedio 13 % real al año desde 1990, aunque en la década de 2010 su ganancia real fue negativa | [PwC Chile, 2025](https://www.pwc.com/cl/es/Sala-de-prensa/2025/El-IPSA-y-la-teoria-del-Arbol-de-Lucas.html) y [Pauta, 2020](https://www.pauta.cl/economia/2020/01/01/resultados-bolsa-chile-siglo-xxi-decada-2010-y-ano-2019.html) | **Estimación** entre ambas: `retorno_real` 6 % en años normales, −10 % en recesión y −20 % en crisis |
| Cuánto se mueve la bolsa en un año (volatilidad) y cuánto sigue cada empresa a la bolsa (beta) | **Sin fuente** (no encontré una cifra publicada del IPSA) | `volatilidad` 16 % normal, 25 % recesión, 35 % crisis; `beta` y `volatilidad` de cada instrumento |
| El dólar sube con la inflación de Chile menos la de Estados Unidos (meta de 2 % de la Reserva Federal) y sube en las crisis | Paridad del poder de compra; meta de inflación de la Reserva Federal | `retorno_real_propio` −0.02 y `beta` −0.3 del dólar (la beta es **estimación**) |
| Dólar a $950 al empezar | Cerca del dólar observado del Banco Central a fines de 2025 | `precio_inicial` del dólar |
| Una orden con precio límite fija el precio máximo de compra o el mínimo de venta, y las que no son permanentes llevan fecha de vencimiento | [Rankia Chile](https://www.rankia.cl/blog/corredores-bolsa/7018432-orden-limite-mercado-stop-que-significan-como-usarlas) y [ficha técnica de la CMF](https://www.cmfchile.cl/sitio/seil/software-manual/ivsob/FichaTecnicaIVSOB.pdf) (campo de fecha en que la oferta pierde vigencia) | **El plazo de 4 semanas es una estimación**: cada corredora pone el suyo; no encontré uno publicado | `vigencia_orden_semanas` 4 |
| Las empresas entregan sus estados financieros a la CMF hasta 60 días después de marzo y septiembre, 75 después de junio y 90 después del cierre del año | [CMF, NCG 431 (2019)](https://www.cmfchile.cl/portal/prensa/625/w4-article-25911.html) | `semanas` de los resultados en `hechos`: las dos semanas antes de cada plazo (12-13, 21-22, 36-37, 47-48) |
| Lo que puede cambiar el precio (una compra, un juicio, un cambio de gerente) se informa a la CMF como hecho esencial y es público | Ley 18.045, artículo 10; [CMF Educa](https://www.cmfchile.cl/educa/) | Los `hechos` y su correo de la corredora |
| Cuántas veces le pasa cada hecho a una empresa y cuánto mueve su precio ese día | **Estimación** (no encontré un dato publicado de la bolsa de Santiago) | `probabilidad`, `probabilidad_fases`, `efecto_min` y `efecto_max` de cada hecho: resultados buenos 15 % por semana de resultados (+2 a +7 %), malos 12 % (−2 a −8 %, más en recesión y crisis), contrato grande, compra de otra empresa, huelga y multa entre 1 y 4 veces cada mil semanas |
| De quienes entran a una empresa grande en una carrera que contrata una empresa de la bolsa, 3 de cada 10 llegan a una de la bolsa | **Del juego** (no hay un dato de cuánta gente trabaja en empresas que cotizan) | `parte_en_bolsa` 0.3 |
| Quien trabaja en una empresa no puede usar ni contar lo que sabe antes de que sea público; usarlo para comprar o vender es delito y la CMF lo multa | Ley 18.045, artículo 165 (deber de reserva, prohibición de uso y deber de abstención); casos de la CMF: [UF 15.000 al gerente de Cencosud](https://www.diarioconstitucional.cl/2026/02/15/corte-suprema-confirma-multa-de-uf-15-000-aplicada-por-la-cmf-a-ejecutivo-de-cencosud-por-uso-de-informacion-privilegiada/), [UF 6.000 y UF 1.000 en otros casos](https://www.cmfchile.cl/portal/prensa/615/w3-article-51678.html) | Los `datos` de adentro (`adentro`), el oficio y la multa de la CMF |
| Los rumores de compra de empresas publicados en la prensa se cumplieron 43 % de las veces (en un año) | [Pound y Zeckhauser, "Clearly Heard on the Street", Journal of Business, 1990](https://rzeckhauser.scholars.harvard.edu/publications/clearly-heard-street-effect-takeover-rumors-stock-prices) | `rumor_cierto` 0.43. **Estimación**: en el juego el rumor se cumple (o no) la semana siguiente |
| Cuán seguido alguien de tu gente cuenta lo que sabe de su pega, cuán seguido corre un rumor, cuánto te tienen que querer | **Estimación** (no hay datos) | `adentro` 0.25 por hecho que viene, `rumor_semana` 0.04 (unos dos al año), `carino_minimo` 60 |
| La multa de la CMF puede llegar a 15.000 UF, o a una parte del valor de la operación, o al **doble de los beneficios obtenidos** con la operación irregular (la CMF elige y fija el monto) | Decreto Ley 3.538, artículo 36 (texto de la Ley 21.000), [letra c](https://iura.cl/21000/36); [BCN](https://www.bcn.cl/leychile/navegar?idNorma=1100517). Casos reales: UF 1.000, 6.000 y 15.000, todos de ejecutivos | **Real:** `cmf_multa_veces` 2, el doble de lo que ganaste o dejaste de perder (letra c, en su máximo). **Del juego:** usar siempre la letra c y su máximo, porque el jugador opera montos chicos; no verifiqué el porcentaje exacto de la letra b |
| Cuán seguido la CMF descubre a quien usa información privilegiada y cuánto tarda | **Estimación** (no hay una tasa publicada de casos descubiertos ni un plazo fijo) | `cmf_probabilidad` 0.25, oficio a las 13 semanas y multa a las 39 |
| Despido por necesidades de la empresa cuando la empresa anda mal, con aviso e indemnización por años de servicio | Código del Trabajo, arts. 161, 162 y 163 (ver más arriba) | El despido del recorte usa la marca `despedido_necesidades` y el finiquito que ya existe |
| Cuán seguido una empresa que informa malos resultados, una multa o una huelga anuncia despidos, y a cuántos les toca | **Estimación** (no hay un dato publicado de la bolsa de Santiago) | `probabilidad_anual` 0.4 del rumor de recorte (cada vez que la empresa informa uno de esos hechos, una vez al año como mucho); la lista llega entre 4 semanas y un año después (`semilla.chile.bolsa.recorte`, fuerza 40); te toca 35 de cada 100 veces, o 24 si le pusiste más empeño (pesos 35, 65 y 45) |
| La junta ordinaria de accionistas se hace dentro de los cuatro meses que siguen al balance anual | Ley 18.046 de sociedades anónimas, [texto en el SII](https://www.sii.cl/pagina/jurisprudencia/ley18046.htm) y [SUSESO](https://www.suseso.gob.cl/612/w3-propertyvalue-96419.html) | **Real:** la junta va en abril (`junta.semana` 16, antes del dividendo de la semana 19). **Del juego:** todas las empresas la hacen la misma semana |
| La citación a junta se publica al menos tres veces en el diario, la primera al menos 10 días antes (antes eran 15) | Ley 18.046, art. 59, [SUSESO](https://www.suseso.gob.cl/612/w3-propertyvalue-96422.html), cambiado por la Ley 21.276 ([BCN](https://www.bcn.cl/leychile/navegar?idNorma=1176044)) | **Del juego:** la citación llega por correo `aviso_semanas` 2 antes (el juego no cuenta días) |
| Cada acción es un voto; con voto acumulativo cada accionista puede juntar sus votos en una persona del directorio | Ley 18.046 (arts. 21 y de elección del directorio; **número de artículo del voto acumulativo por confirmar**) | **Real:** tus votos son tus acciones. **Aritmética:** para asegurar una silla de 7 se necesita más de 1 de cada 8 votos (`sillas` 7) |
| El controlador nombra cerca del 77 % de los directores de las empresas del IPSA y las AFP cerca del 13 % | Humanitas, citado por [Diario Financiero](https://www.df.cl/mercados/banca-fintech/el-peso-de-los-accionistas-controladores-en-las-empresas-ipsa-definen-ocho) | **Estimación** a partir de eso: `controlador` 0.52 y `fondos` 0.18 de las acciones en todas las empresas; el resto vota en contra entre 0 y `en_contra_max` 0.04 |
| La junta la preside quien preside el directorio; los accionistas presentes pueden pedir la palabra y lo que se dice queda en el acta | Práctica de las juntas de sociedades anónimas (Ley 18.046 y su reglamento); no se buscó el artículo exacto | **Estimación razonable** (Isaias, 06-12-2026: dejarla así): quien preside el directorio preside la junta y está en la tarima. **Del juego:** ir en persona es opcional (se puede votar por celular), se va a una sola junta al año porque todas son la misma semana, y al saludar o pedir la palabra conoces a quien preside (para llegar a gerente general, parte 4c) |
| Edad de quien preside el directorio | No hay una cifra pública de la edad de los presidentes de directorio del IPSA | **Estimación razonable** (Isaias, 06-12-2026: dejarla así): entre `StockMeetingRules.ChairMinAge` 55 y `ChairMaxAge` 72 años; no trabaja en la empresa (es directora o director, no empleado) |
| El gerente general lo designa el directorio, que lo puede revocar cuando quiera; no se asciende a ese cargo | Ley 18.046 de sociedades anónimas, art. 49 ([SII](https://www.sii.cl/pagina/jurisprudencia/ley18046.htm)); Revista Actualidad Jurídica N° 23, UDD (2011) | **Real:** `gerencia` en `economia.bolsa` y el cargo `cargo.gerente_general` con `"directorio": true` en contabilidad, software y psicología (Mercado parte 4c) |
| La mitad de los gerentes generales de las empresas grandes dura menos de 4,7 años en el cargo (promedio cerca de 7) | [ESE Business School, duración del CEO en el cargo (2020)](https://ese.cl/ese/site/artic/20200727/asocfile/20200727153026/duracio__n_ceo_en_el_cargo.pdf), con datos de la CMF; [La Tercera](https://www.latercera.com/pulso/noticia/ipsa-la-mitad-de-los-gerentes-generales-tiene-menos-de-cinco-anos-en-el-cargo/2JPOQIPZ7RFUBKTG4LD7CNCWZE/) | **Real:** `salida_anual` 0,147 (ln 2 / 4,7: con esa probabilidad al año, la mitad se va antes de 4,7 años), además de jubilar a los 65 |
| Cerca del 80 % de los cambios de gerente general en las empresas del IPSA eligieron a alguien de adentro | Luis Hernán Cubillos, citado por [Pauta (2018)](https://www.pauta.cl/actualidad/2018/12/06/que-busca-una-empresa-en-un-nuevo-ceo.html) | **Real:** `internos` 0,8 es tu mejor opción contra alguien de afuera. **Del juego:** esa opción se multiplica por tu desempeño (de 0 a 1), más 0,15 si tu respuesta calza con cómo le va a la empresa (menos 0,15 si va contra eso) y más 0,1 si quien preside el directorio te conoce y confía en ti (`confianza_minima` 55) |
| Sueldo base de un gerente general de una empresa grande: mediana $17,1 millones brutos al mes (cuartiles $12,4 y $20,5 millones), sin bonos | Robert Half, Guía Salarial 2027 (noviembre de 2026), citada por [Emol](https://www.emol.com/noticias/Economia/2026/11/03/1215972/salarios-altos-cargos-gerencias-chile.html) | `sueldo` 16.400.000: la mediana llevada a precios de fines de 2025 (los del paquete), con un IPC de cerca de 4 % |
| Periodo de bloqueo: directores, gerentes y ejecutivos principales no pueden comprar ni vender acciones de su empresa en los 30 días antes de publicar sus estados financieros trimestrales o anuales | Ley 18.045 de mercado de valores, art. 16 inciso quinto (agregado por la Ley 21.314 de 2021); [CMF](https://www.cmfchile.cl/portal/prensa/615/w3-article-86565.html) | **Real:** aplica al gerente general y al cargo desde el que se elige (gerencia de finanzas, CTO, dirección). **Estimación:** `meses_resultados` marzo, mayo, agosto y noviembre, por los plazos generales para publicar estados financieros (anual hasta fines de marzo, trimestrales unos dos meses después de cada trimestre); **número de la norma de la CMF por confirmar**. El juego mide meses: el mes de la publicación es el bloqueo |
| Cuánto tiempo y desempeño pide el directorio, y cuándo te llama por conocerte | **Estimación del juego:** `meses_minimos` 24 en el cargo más alto, `desempeno_minimo` 65; si no estás arriba pero quien preside el directorio confía en ti, te llama 35 % de las veces (`por_conocidos`) y tu opción vale la mitad (`peso_conocidos`). La entrevista es `semanas_entrevista` 2 después del llamado y la decisión `semanas_decision` 2 después de la entrevista | Mercado parte 4c |
| Quién compite contigo | **Del juego:** siempre una persona de afuera que trajo la consultora (gerente en otra empresa, de la edad de los gerentes de la bolsa, 48 a 58). Si gana, es tu nueva jefatura | En la vida real puede haber varias personas de adentro y de afuera |
| Cuántas acciones tiene cada empresa | **Del juego**, parecidas a empresas reales del IPSA de su rubro (por ejemplo, el Banco Nacional tiene tantas como el Banco de Chile) | `acciones_emitidas` de cada acción |
| Bono por resultados | **Estimación**: no es obligatorio por ley (la gratificación legal del art. 47 es otra cosa); muchas empresas grandes lo pagan cuando les va bien | `probabilidad_anual` 0.5 cuando la empresa informa buenos resultados; un sueldo líquido |

## Pedir el crédito entre los dos (D7b-1d-4, `economia.vivienda.comprar.suma_pareja`, 2026-12-05)

Pedido de Isaias del 04-12-2026: realismo y pequeños retos. Tu pareja tiene que aceptar firmar y el banco la revisa como a ti.

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Codeudor relacionado (cónyuge o conviviente civil): renta del titular desde 23 UF, del codeudor desde 16 UF, historial crediticio al día. Codeudor no relacionado (pareja sin vínculo legal): renta del titular desde 50 UF y conjunta desde 70 UF. El codeudor responde por la deuda si el titular no paga | [Bci, valida tu preaprobación](https://www.bci.cl/personas/credito-hipotecario/valida-preaprobacion) | `renta_pareja_con_union` 16, `renta_titular_sin_union` 50 y `renta_conjunta_sin_union` 70 (UF). Matrimonio o Acuerdo de Unión Civil (`union.chile.matrimonio`, `union.chile.auc`) cuentan como unión. El mínimo de 23 UF del titular solo no se aplica todavía |
| Quién puede complementar renta: cónyuge, familiar directo o un conviviente con hijos en común | [The Clinic, complementar renta (2022)](https://www.theclinic.cl/2022/09/28/complementar-renta-la-alternativa-para-adquirir-una-propiedad/) | Por ahora solo la pareja con la que vives. Padres, hermanos o hijos como codeudores quedan para después |
| Antigüedad y contrato del codeudor: contrato y liquidaciones de sueldo | [CMF Educa, cómo obtener un crédito hipotecario](https://www.cmfchile.cl/educa/621/w3-article-27376.html) | Se le piden los mismos `meses_trabajo` que a ti y que no trabaje informal |
| Que tu pareja acepte firmar | — | **Estimado (diseño del juego)**: firma si te tiene cariño desde 60 y confianza desde 50; contesta en 1 semana por Mensajito y, si dice que no, puedes volver a preguntar en 8 semanas |

## Pensión de invalidez (D8-3a, 2026-12-04, `salud/invalidez.json`)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Invalidez parcial con pérdida de capacidad de trabajo de 50 % o más y menor a dos tercios; total con dos tercios o más. La decide la Comisión Médica Regional | DL 3.500, art. 4; [ChileAtiende, ficha 5262](https://www.chileatiende.gob.cl/fichas/5262-pension-de-invalidez-del-sistema-de-pensiones-afp); Superintendencia de Pensiones | `parcial_desde: 0.5`, `total_desde: 0.667` |
| La comisión tiene 60 días para el dictamen; el primer dictamen da una pensión transitoria por tres años | Superintendencia de Pensiones, Compendio de Pensiones | `dictamen_semanas: 8`. La nueva evaluación a los tres años va en D8-3c |
| El rechazo se reclama a la Comisión Médica Central dentro de 15 días hábiles | Superintendencia de Pensiones, Compendio, "Procedimiento de reclamo del dictamen de invalidez" | `reclamo_plazo_semanas: 3` |
| Cubierto por el seguro de invalidez: 70 % del ingreso base con invalidez total y 50 % con parcial. Sin cobertura: 100 % y 70 % de la pensión que da el saldo propio | DL 3.500, art. 56; folletos "Pensión de invalidez" de las AFP (Habitat 2022, ProVida) | `pension_total: 0.7`, `pension_parcial: 0.5`, `sin_seguro_parcial: 0.7` |
| El ingreso base es la suma de las remuneraciones imponibles de los últimos diez años dividida en 120 | DL 3.500, art. 57 (texto en SUSESO y en el Compendio de Pensiones) | `anios_ingreso_base: 10`; se promedia cada mes con contrato |
| Pensión básica solidaria de invalidez: $250.275 al mes, de 18 a 64 años, para el 80 % más vulnerable, sin derecho a otra pensión. Quien tiene una pensión de invalidez menor recibe un aporte hasta ese monto | [ChileAtiende, ficha 5178](https://www.chileatiende.gob.cl/fichas/5178-pension-basica-solidaria-de-invalidez); Superintendencia de Pensiones | `pension_solidaria: 250275` |
| Dictámenes con invalidez aprobada: 42,9 % (33.932 pronunciamientos en el semestre) | Superintendencia de Pensiones, [Informe de calificación de invalidez, primer semestre de 2024](https://www.spensiones.cl/portal/institucional/594/articles-16105_recurso_1.pdf) | `aprobacion: 0.429` |
| Rechazos que cambian a invalidez después del reclamo del afiliado: cerca de 4,6 % | Superintendencia de Pensiones (presentación del proyecto que modifica el SIS, 2024) | `reclamo_gana: 0.046` |
| La invalidez no es causa de despido | Código del Trabajo, art. 161 bis | El jugador decide: media jornada, seguir o dejar la pega |
| Licencias de más de 52 semanas: la COMPIN se pronuncia sobre si la persona se recupera y la deriva a pedir la pensión de invalidez | SUSESO, Compendio de licencias médicas | Mientras dura el trámite, el médico renueva la licencia cada 30 días (`licencia_dias`) |

## Ayudas técnicas de la invalidez (D8-3b parte 3, 2026-12-06, `salud/invalidez.json`: `secuelas`, `ayudas`, `ayuda_estado`)

| Dato | Fuente | En el juego |
|---|---|---|
| Silla de ruedas estándar plegable: $73.990 a $144.990 nueva | [Lider](https://www.lider.cl/ip/salud-y-bienestar/silla-de-ruedas-estandar/07249386148249), [Easy](https://www.easy.cl/silla-de-ruedas-standard-plegable-gris-mk00e8i7ux/p) (diciembre de 2026) | `precio: 110000` (el medio del rango) |
| Bastón ortopédico de aluminio: $6.990 a $29.990 | Falabella, Paris (diciembre de 2026) | `precio: 15000` |
| Barra de apoyo de acero inoxidable: $8.390 a $48.990 | [Sodimac](https://www.sodimac.cl/sodimac-cl/category/scat922150/Seguridad-Bano-y-Movilidad-Reducida) (diciembre de 2026) | `precio: 30000` (con tornillos) |
| Lupa con luz LED: $15.729 a $40.990 | Lider, Mercado Libre, Falabella (diciembre de 2026) | `precio: 29000` |
| Ayudas técnicas de Senadis: se postula una vez al año (convocatoria 2026 del 5 de marzo al 7 de abril), con inscripción en el Registro Nacional de la Discapacidad, estar en el 70 % más vulnerable del Registro Social de Hogares (requisito nuevo de 2026) e indicación médica; se pueden pedir hasta dos ayudas; están las sillas de ruedas | [ChileAtiende, Programa regular de ayudas técnicas](https://www.chileatiende.gob.cl/fichas/140696-programa-regular-de-ayudas-tecnicas), [Ventanilla Única Social](https://www.ventanillaunicasocial.gob.cl/ficha/acceso/ayudas-tecnicas-personas-discapacidad) | `meses_postulacion: [3, 4]`, `tramo_ingresos: 0.7` |
| Entre el 28 % y el 35 % de las personas de 65 años o más se cae cada año | OMS, Informe mundial sobre la prevención de las caídas en la vejez (2007) | `caidas_al_ano: 0.3` en movilidad reducida y fatiga crónica |

Estimaciones de las ayudas técnicas (marcadas en los bocetos que aprobó Isaias el 05-12-2026):
- `precio_usada: 80000` de la silla: avisos de segunda mano de 2022 y 2023 en Yapo pedían cerca de $105.000, en precios de esos años.
- Precio del bastón guiador ($15.000), la silla con brazos ($60.000) y el tensiómetro ($30.000): sin fuente todavía.
- Senadis: `mes_respuesta: 8` (agosto) y `aprobacion: 0.6` (los cupos alcanzan para algunos): sin dato publicado del plazo ni de cuántos aprueban.
- El tramo del Registro Social de Hogares se estima con el ingreso de la persona (sueldo y pensión) frente a los tramos de la ESI (`ingresos_del_pais`): el registro real mira el hogar entero.
- La inscripción en el Registro Nacional de la Discapacidad se da por hecha con la invalidez aprobada (el trámite propio llega con la credencial, idea 13).
- Lo que cambia: sin silla o bastón no pasan los momentos fuera de la casa (plaza, micro, carrete); sin lupa el desempeño en la pega baja 10 puntos al mes (`sin_ella_rindes_menos`); la barra baja las caídas a la mitad (`baja_caidas: 0.5`). Son traducciones al juego de lo que hace cada ayuda, sin una cifra publicada.
- Para personas con invalidez de cualquier edad se usa la cifra de caídas de la OMS para mayores de 65.

Estimaciones por revisar (no encontré la cifra publicada o no pude abrir el documento desde acá):
- La tasa de aprobación (42,9 %) y la del reclamo (4,6 %) salen de los resultados de un buscador, no del PDF abierto: hay que confirmarlas. No sé si el 42,9 % es de todas las solicitudes o de un grupo.
- `parte_total: 0.7` (cuántas de las aprobadas son invalidez total), `aprobacion_fuerte: 0.25`, `aprobacion_exagera: 0.3` y `reclamo_gana_con_examen: 0.1`: sin dato. Son decisiones del jugador con un efecto razonable: hacerse el fuerte o exagerar bajan la probabilidad, y un examen nuevo la sube.
- `cita_semanas: 3` y `reclamo_respuesta_semanas: 8`: sin plazo publicado. `precio_examen: 60000`: un examen de imágenes particular con bono, sin fuente.
- Las probabilidades de que una licencia termine con secuela (`causas`: cáncer 0,3; infarto 0,2; diabetes complicada 0,25; choque de tránsito 0,08; accidente del trabajo o de trayecto 0,03): sin dato publicado que calce. Como referencia, las comisiones médicas ven cerca de 68.000 casos al año para unos 6 millones de cotizantes; el juego queda por debajo porque todavía no tiene las causas más comunes (salud mental y dolencias de huesos y músculos).

Simplificaciones:
- El seguro cubre a quien trabaja con contrato o a honorarios. La ley también cubre al cesante hasta 12 meses después de su última cotización (DL 3.500, art. 54); el juego todavía no lo hace, porque la invalidez nace de una licencia y sin trabajo no hay licencia.
- La pensión solidaria se entrega sin revisar el 80 % más vulnerable: el juego no tiene Registro Social de Hogares.
- El ingreso base no cuenta como cero los meses sin cotizar dentro de los diez años, y usa el sueldo de hoy mientras no haya promedio.
- No se descuenta el 7 % de salud de la pensión (tampoco se hace con la jubilación). La pensión se paga desde el mes siguiente al dictamen y no se devuelve lo cobrado por licencia mientras tanto.
- El accidente del trabajo todavía paga como los demás (por la AFP o el Estado): la pensión de la mutual (Ley 16.744: 70 % o 35 % del sueldo base) va en D8-3c, junto con la nueva evaluación a los tres años y el paso a la pensión de vejez a los 65.
- El infarto ahora da licencia (60 días con rehabilitación, 30 sin ella): estimación, sin fuente.

La comisión médica (D8-3b parte 2, 2026-12-05):
- No hace falta llevar exámenes para pedir la pensión; los antecedentes que lleves se consideran pero no deciden solos, y los exámenes que hagan falta los pide la comisión, con financiamiento compartido entre el afiliado y la AFP según su ingreso ([Superintendencia de Pensiones: ¿Debo presentar antecedentes médicos?](https://www.spensiones.cl/portal/institucional/594/w3-article-2965.html)). Por eso la carpeta del juego se muestra pero no cambia la probabilidad, y los exámenes de la comisión todavía no se cobran: falta el porcentaje de copago por tramo de ingreso.
- Quien preside la comisión es una médica o un médico de 45 a 66 años: estimación, sin fuente.


## Los papeles de la casa: promesa, tasación y títulos (D7b-2a-1, `economia.vivienda.comprar.tramites`, 2026-12-05)

Bocetos D7b-2 aprobados por Isaias el 05-12-2026, con los retos que tienen base real y las estimaciones marcadas.

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Pasos de la compra con crédito: preaprobación, promesa de compraventa ante notario, tasación del banco, estudio de títulos, escritura, firma e inscripción en el Conservador | [CMF Educa](https://www.cmfchile.cl/educa/621/w3-article-27374.html) y [Remax, pasos para comprar](https://www.remax-first.cl/?p=5035) | Los siete pasos de "Mis trámites" |
| La tasación y el estudio de títulos los encarga el banco y los paga quien pide el crédito (Falabella: tasación UF 2,5 y estudio de títulos UF 2,5) | [Banco Falabella, costos del hipotecario](https://content.bancofalabella.cl/documentos/Costos_Gastos_hipotecario.pdf) y [Bci, gastos operacionales](https://www.bci.cl/corporativo/preguntas-frecuentes/que-son-los-gastos-operacionales-del-credito) | El cobro llega en 2a-2 (plata para la firma). Al contado, el estudio de títulos lo hace un abogado que contratas |
| Inscripción en el Conservador: 0,2 % del valor con tope de $264.200 y unos 7 días hábiles | [ChileAtiende](https://www.chileatiende.gob.cl/fichas/12120/1/pdf) | Va en 2a-2 |
| La promesa es un contrato con plazo y multa; la garantía se pierde si no firmas por tu culpa (Código Civil, art. 1554 y cláusula penal) | [BCN, Código Civil](https://www.bcn.cl/leychile/navegar?idNorma=9581) | `garantia` 0,1: **estimación** (práctica de mercado, entre 5 % y 10 %) |
| Plazo para firmar la escritura | Práctica de mercado, de memoria | `semanas_firmar` 9 (unos 60 días), `semanas_firmar_largo` 13 (90 días): **estimación** |
| Vigencia de la preaprobación | Práctica de los bancos, de memoria | `vigencia_preaprobacion` 9 semanas (60 días): **estimación** |
| Que los dueños acepten una cláusula o una rebaja | — | `acepta_clausula` 0,6 y `acepta_rebaja` 0,5: **estimado (diseño del juego)** |
| Que la tasación salga bajo el precio | — | `tasacion_baja` 0,2 (1 de 5, como los bocetos) y `tasacion_baja_negociada` 0,12 si ya ofreciste menos; entre 2 % y 6 % bajo el precio: **estimado** |
| Problemas en los títulos de casas usadas: ampliaciones sin recepción final y herencias sin posesión efectiva | Casos habituales que nombran CMF Educa y los corredores | `problema_titulos` 0,125 (1 de 8 casas usadas; no en departamentos), mitad y mitad entre los dos problemas, arreglo en 6 a 10 semanas, y el banco presta sobre el 85 % de la tasación si sigues igual: **estimado** |

## La firma de la casa: plata para la firma, escritura e INSCRITO (D7b-2a-2, `economia.vivienda.comprar.tramites`, 2026-12-05)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| Tasación UF 2,5 y estudio de títulos y borrador de escritura UF 2,5, a cargo de quien pide el crédito | [Banco Falabella, costos del hipotecario](https://content.bancofalabella.cl/documentos/Costos_Gastos_hipotecario.pdf) y [Bci, gastos operacionales](https://www.bci.cl/corporativo/preguntas-frecuentes/que-son-los-gastos-operacionales-del-credito) | `gastos`: `tasacion` 2,5 UF (solo con crédito) y `titulos` 2,5 UF (al contado, el abogado que contratas, mismo monto: **estimación**) |
| Impuesto de timbres y estampillas: 0,066 % por mes de plazo con tope de 0,8 % del crédito (los hipotecarios llegan al tope) | DL 3.475, art. 1 n° 3; [CMF Educa](https://www.cmfchile.cl/educa/621/w3-article-27374.html) | `timbres` 0,8 % del crédito |
| Inscripción en el Conservador: 0,2 % del valor con tope de $264.200; unos 7 días hábiles | [ChileAtiende](https://www.chileatiende.gob.cl/fichas/12120/1/pdf) | `conservador` 0,2 % del precio, tope 264.200 (en pesos de 2026: no sube con la inflación del juego, simplificación). El INSCRITO llega en `semanas_inscripcion` 2 a 4 (con el trámite del banco y la notaría: **estimación**) |
| El dominio pasa con la inscripción en el Conservador | [BCN, Código Civil art. 686](https://www.bcn.cl/leychile/navegar?idNorma=9581) | La casa es tuya recién con el INSCRITO (`Registered`) |
| Total de gastos de 1,2 a 2,1 % del precio | [RE/MAX First](https://www.remax-first.cl/?p=5035) | Con el depto de los bocetos (UF 2.800, crédito UF 2.240) da UF 31,5, cerca de 1,1 % |
| Notaría | Varía por notaría; sin arancel único | `notaria` 3 UF: **estimación** |
| Días para dar la firma y para correrla | — | `semanas_firma` 1 a 2, `semanas_correr_firma` 2, `aviso_semanas` 1: **estimado (diseño del juego)** |
| Las foja y el número de la inscripción | — | Números al azar de cinco cifras (solo para mostrar) |

## Las llaves, la mudanza y el dividendo (D7b-2a-3, `economia.vivienda.comprar.tramites` y `economia.deudas`, 2026-12-05)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| El crédito hipotecario se paga en UF con cuota fija (dividendo), con la tasa anual dividida en 12 como en la cotización del banco | Mismo cálculo que las cotizaciones de Mi Techo (D7b-1a) | `deuda.chile.hipotecario`: `reajustable`, `tasa_nominal`, la tasa del banco que te prestó y los años que elegiste |
| El seguro de incendio es exigido por ley en el crédito hipotecario y el de desgravamen lo exigen los bancos; van en el dividendo | [CMF Educa, seguros asociados a créditos hipotecarios](https://www.cmfchile.cl/educa/621/w3-article-1753.html), [¿Hay seguros obligatorios?](https://www.cmfchile.cl/educa/621/w3-article-27508.html) | `seguros_mes` 0,04 % de lo que se debe (el mismo de las cotizaciones) |
| El desgravamen paga la deuda si el deudor muere | [CMF Educa, seguro de desgravamen](https://www.cmfchile.cl/educa/621/w3-propertyvalue-570.html) | `se_extingue_al_morir`: el crédito no pasa a la herencia |
| El contrato de arriendo suele pedir avisar con 60 días; si te vas antes, pagas la renta que falta; la garantía se devuelve al entregar | Modelos de contrato y guías ([MercadoLibre](https://www.mercadolibre.cl/blog/re-guia-como-terminar-un-contrato-de-arriendo), [El Dínamo](https://www.eldinamo.cl/buen-dato/2023/11/17/como-obtener-la-devolucion-del-mes-de-garantia-en-un-arriendo/)); la ley ([Ley 18.101](https://www.bcn.cl/leychile/navegar?idNorma=29526)) deja el plazo al contrato | `aviso_arriendo_meses` 2: **estimación** (lo habitual en los contratos, no una regla de la ley) |
| Semanas entre el INSCRITO y la entrega de las llaves | — | `semanas_llaves` 1 a 2: **estimado (diseño del juego)** |

## El vecino y el certificado de dominio (D7b-2a-4, `economia.vivienda.comprar.tramites`, 2026-12-05)

| Dato | Fuente | Valor en el juego |
|---|---|---|
| En un condominio, la deuda de gastos comunes sigue a la vivienda: el dueño nuevo responde por lo que se debía antes de comprar; el vendedor debe declarar en la escritura si está al día, pero omitirlo no anula la venta | [Ley 21.442, art. 6](https://www.bcn.cl/leychile/navegar?idNorma=1174663); [RE/MAX First](https://www.remax-first.cl/gastos-comunes-ley-21442-chile/); [Diario Constitucional](https://www.diarioconstitucional.cl/2026/07/09/la-evolucion-de-la-copropiedad-inmobiliaria-en-chile-una-mirada-critica-desde-la-ley-n-21-442-y-el-derecho-comparado-por-joaquin-guerrero-reyes/) | Se cobra el día de las llaves (`movimiento.deuda_gastos_comunes`), salvo que le hayas preguntado al vecino antes de la promesa |
| Cuántos meses deben los dueños cuando hay deuda | — | `meses_deuda_gastos_comunes` 2 a 8: **estimación** |
| Qué tan seguido una casa usada esconde humedad, ruido de vecinos o deuda de gastos comunes | — | `secretos_casa` humedad 20 %, ruido 15 %, deuda 10 % (solo viviendas con gastos comunes): **estimación** |
| Cuánto cuesta tratar la humedad (sellar, ventilar, repintar con antihongos) | — | `arreglo_humedad` UF 10: **estimación** |
| Cuánta alegría quita el ruido de los vecinos al mudarse | — | `ruido_felicidad` 4: **estimación (diseño del juego)** |
| El certificado de dominio vigente (copia con vigencia) se pide en línea al Conservador y cuesta $4.600 | [ChileAtiende, ficha 436](https://www.chileatiende.gob.cl/fichas/436-copia-de-inscripcion-con-vigencia-o-dominio-vigente-del-registro-de-propiedad) | `certificado_dominio` UF 0,12 (≈ $4.600) y llega la semana siguiente |
| En Chile hay estafas en que alguien vende una propiedad con carnet falso haciéndose pasar por el dueño | [Meganoticias, Zapallar 2025](https://www.meganoticias.cl/nacional/491375-abogado-parcela-zapallar-fraude-notaria-santiago-centro-pdp-8-7-2025.html); [The Clinic](https://www.theclinic.cl/2025/07/14/firmaron-ante-notario-con-cedulas-falsas-y-traspasaron-terreno-de-1-500-millones-en-zapallar-el-metodo-de-estafa-que-abre-dudas-sobre-la-seguridad-notarial/); [T13, 2026](https://www.t13.cl/noticia/nacional/notario-acusado-suplantacion-identidad-venta-irregular-dos-casas-1000-millones-14-4-2026) | `falso_dueno` 5 % de las compras: **estimación, decisión de Isaias del 05-12-2026** (no hay estadística pública; es un reto del juego para crear preocupación, en la vida real es más raro). Si no pides el certificado, lo descubre el estudio de títulos y pierdes la garantía |

## Con quién naces (`familia_al_nacer`, familias distintas parte 1, 2026-12-06)

- **Con mamá y papá juntos (8.100 de 10.000):** el Mapa de la Niñez (Fundación Colunga, Unholster y Subsecretaría de la Niñez, con Casen) muestra que en 2022 el 69 % de los menores de 18 vive con sus dos papás y cerca del 30 % con uno solo ([La Tercera](https://www.latercera.com/la-tercera-sabado/noticia/mapa-de-la-ninez-porcentaje-de-ninas-y-ninos-que-viven-en-hogares-biparentales-disminuye-casi-30-puntos-desde-1990/YWTS2Z2ZT5HZTDWII6G3ZYWU7U/)). Al nacer la parte con ambos es mayor: el resto aparece con los años (separaciones, muertes; parte 2). Meta comprobable: a los 17, ~69 % con ambos.
- **Solo con mamá (1.800) y papá que no reconoce (`papa_no_reconoce` 0,61):** el Registro Civil ("Radiografía al Chile de hoy: Registros 2016") informa que el 73 % nace fuera del matrimonio y que el 85 % de ellos tiene reconocidos a ambos padres: ~11 % de todos los nacimientos sin papá reconocido, que es 0,61 de los que nacen solo con su mamá. En 8 de cada 10 hogares de un solo padre o madre está la mamá ([CIPER](https://www.ciperchile.cl/2024/04/08/hogares-monomarentales/)). **ESTIMADO:** el 18 % al nacer sale de esos datos, no de una tabla directa.
- **Solo con papá (30):** ESTIMADO, muy poco frecuente al nacer; casi siempre pasa después.
- **Familia (50) y residencia (20):** Defensoría de la Niñez, Informe Anual 2025: 15.384 niños en cuidado alternativo, 10.259 en familias de acogida (73 % familia extensa) y 5.125 en residencias; el 8,1 % de los de residencias tiene entre 0 y 1 año (~400 bebés) frente a ~154.000 nacimientos en 2024 (INE). La ley que creó Mejor Niñez busca que ningún menor de 3 años viva en una residencia.
- **Con abuelos (`con_abuelos` 0,23):** Casen 2022, tabla 48 de Niños, Niñas y Adolescentes: el 23 % de los hogares con menores tiene allegamiento interno (más de un núcleo en la casa).
- **Hermanos mayores (45/33/14/8):** ESTIMADO desde la fecundidad del INE (1,16 hijos por mujer en 2023). Confirmar con el cuadro NV-8 del Anuario de Estadísticas Vitales (orden de nacimiento vivo). Años entre hermanos (2 a 6): ESTIMADO, confirmar con el cuadro NV-10 (intervalo entre nacimientos).

## Enfermedades comunes con causa (enfermedades comunes parte 1, 2026-12-06, `events/salud_enfermedades.json` de Chile y `salud/ficha.json` de base)

Cuáles son las más comunes:
- Licencias médicas 2024 (SUSESO, citado por La Tercera, licencias autorizadas): salud mental 30,2 %, musculoesqueléticas 17,6 %, respiratorias 16,2 %. https://www.latercera.com/pulso/noticia/licencias-medicas-subieron-21-en-2024-impulsadas-unicamente-por-trabajadores-afiliados-a-fonasa/7ETRP5L6LBHR5GVUGKHWV5V7ZU/
- Licencias curativas de isapres 2024 (Superintendencia de Salud): salud mental 24,5 %, respiratorias 21,1 %. https://www.superdesalud.gob.cl/app/uploads/2026/03/iii-informe-de-lm-por-diagnostico-sistema-isapre.pdf
- Encuesta Nacional de Salud 2016-2017 (MINSAL): hipertensión 27,6 %, diabetes 12,3 %, obesidad 34,4 %, depresión 6,2 %. https://ipsuss.cl/ipsuss/site/docs/20171122/20171122142253/ens_2016_17_primeros_resultados.pdf
- La influenza circula en invierno (campaña de invierno, MINSAL): por eso el momento de la influenza solo pasa de mayo a septiembre. https://www.minsal.cl/campana-de-invierno-2024-influenza-es-el-virus-de-mayor-circulacion-en-la-semana-epidemiologica-18/

**ESTIMACIONES (por confirmar):**
- La probabilidad al año de cada momento (resfrío 0,25; influenza 0,12 en los meses de invierno; gastroenteritis 0,08; lumbago 0,06; tendinitis 0,03; estrés y ansiedad 0,06; depresión 0,004 (bajó de 0,03 el 21-12-2026: con 0,03 la tenía el 78 % de las vidas; con 0,004 la tiene ~17 % de las vidas entre los 18 y los 60, cerca de lo que se estima para la depresión mayor alguna vez en la vida); insomnio 0,05) se estimó con el peso de cada grupo en las licencias y la prevalencia de la ENS: es lo que hace que la persona se detenga o vaya al médico, no cada molestia.
- Cuánto multiplica cada causa (`por` en `salud/ficha.json` de base: invierno ×2, hijos en el jardín ×1,5, micro llena ×1,2, sin energía ×1,5, verano ×1,5, mala alimentación ×1,4-1,5, cargar peso ×2,5, sin deporte ×1,3-1,5, computador todo el día ×2, bandejas ×1,5, cuentas atrasadas ×1,3-2, pega agotadora ×1,5, buscando pega ×1,5, duelo ×2,5, cesantía larga ×2, soledad ×1,8, estrés reciente ×2, turnos de noche ×1,5, mayor de 65 ×1,5): la dirección sale de los estudios (la carga física y el lumbago, el desempleo y la depresión), el número es una estimación.
- La hipertensión y la diabetes bajaron su probabilidad base (0,02 → 0,016 y 0,012 → 0,009) para que, con las causas de una vida común, el promedio quede cerca de lo de antes.
- Las licencias de cada enfermedad (influenza 7 días, lumbago 10, tendinitis 7, estrés 21, depresión 60): estimación; la pantalla las dice en semanas.
- El momento genérico "Te enfermaste" bajó de 0,6 a 0,35 al año porque ahora la gripe y el estómago tienen su propio momento.

### Lo que pasa si no vas al médico (campo `sin_tratar` de `salud/ficha.json` de base, B3, 27-12-2026)

- Complicación de la influenza por edad: hospitalizaciones por cada caso con síntomas, CDC, temporada 2014-2015: cerca de 0,6 % de 18 a 49 años, 1,1 % de 50 a 64 y 9 % desde los 65. Es dato de Estados Unidos. https://archive.cdc.gov/www_cdc_gov/flu/about/burden/2014-2015.html

**ESTIMACIONES (por confirmar):**
- La probabilidad de que se pase sola cada mes (resfrío y estómago 0,95; influenza 0,9; lumbago 0,5; tendinitis 0,3; estrés e insomnio 0,2; depresión 0,1; clamidia y gonorrea 0,05; sífilis 0,02) y la salud que quita cada mes que sigue (1 a 4 puntos).
- Llegar a 15 de salud con algo sin tratar termina en urgencia, y andar 3 meses con la salud bajo 40 multiplica por 1,5 el riesgo de las enfermedades que van y vienen: la dirección es la de la vida real, el número es del juego.

### Chequeo, tabaco y cáncer (B3, 27-12-2026)

- Cáncer antes de los 75 años: 15,5 % (hombres 16,7 %, mujeres 14,4 %), GLOBOCAN 2022, Chile. https://gco.iarc.who.int/media/globocan/factsheets/populations/152-chile-fact-sheet.pdf
- Fumar multiplica por 1,45 el riesgo de cáncer: estudio de seguimiento en Corea (PMC9413414). Un papá o una mamá con cáncer, por 1,18: estudio PLCO de Estados Unidos (PMC11939111), medida indirecta.
- Examen de Medicina Preventiva, gratis una vez al año: https://www.superdesalud.gob.cl (GES).
- Cajetilla de 20: $3.500, la marca más vendida según el informe de tabaco de la OMS (dato de 2020, repetido en 2023). No encontramos un precio oficial más nuevo. Cigarros al día de quien fuma todos los días: 10,4 (Encuesta Nacional de Salud 2009-2010, informe de Chile al convenio marco de la OMS, 2014). https://cdn.who.int/media/docs/default-source/country-profiles/tobacco/who_rgte_2021_chile.pdf
- Encontrarlo a tiempo cambia mucho: a los 5 años vive cerca del 90 % de quienes lo tenían localizado y del 27 % de quienes ya lo tenían repartido (SEER, Estados Unidos, 1975-2015).

**ESTIMACIONES (por confirmar):**
- Con el chequeo al día, la mitad de los cánceres se encuentran a tiempo, y ahí quitan 9 de salud en vez de 25 y la licencia es de 45 días en vez de 90.
- Que el riesgo crece con la cuarta potencia de la edad (la forma usual de la curva), y que las causas suman 1,12 en promedio en toda la población.
- La probabilidad de que quien probó el cigarro a los 13-17 llegue a comprar su propia cajetilla (0,3 al año entre los 18 y los 34).

## Cuántas vidas logran cada sello (campo "sellos", D15-6f)

No es un dato de la vida real: es lo que pasa en el juego. Se midió el 06-12-2026 jugando 400 vidas de Chile hasta el final con el simulador (`dotnet run -c Release --project tools/MistakesLife.Simulator -- 400 105 --pais pais.chile`, sección "Sellos" del informe). Al cambiar mucho el contenido, se vuelve a medir y se copia la línea del informe.

- **Excepción, `casa` 0,570: dato real, no del simulador** (decisión de Isaias del 06-12-2026). Comprar casa lo decide el jugador (ahorrar o no), y el simulador juega con decisiones automáticas que compran poco (0,285). Por eso se usa la vida real: Casen 2022, el 57 % de los hogares de Chile es propietario de su vivienda ([Minvu, resultados de vivienda Casen 2022](https://www.minvu.gob.cl/noticia/ministros-montes-y-toro-presentaron-los-resultados-de-la-encuesta-casen-el-deficit-habitacional-cuantitativo-alcanza-las-552-046-viviendas-en-el-pais/)). Al volver a medir, no copiar el `casa` del informe.
- **`pareja`** cuenta a quien tuvo pareja alguna vez (la tiene, enviudó o le quedó un ex), no solo la pareja del final (cambio del 06-12-2026: subió de 0,470 a 0,793).

## Tus papás se separan (familia_crecer.json)

- `probabilidad_anual` 0,0085: calculada para pasar de 81 % de niños que nacen con ambos papás juntos a ~69 % que siguen con ambos a los 17 (Casen 2022, Mapa de la Niñez): 1 − (0,69/0,81)^(1/17) ≈ 0,0094, menos lo que ya baja por muerte de un papá.
- Con quién se queda el niño (72 % mamá, 18 % papá, 10 % compartido): ESTIMADO. Casen 2022 dice que 8 de cada 10 hogares con un solo papá los encabeza la mamá; el cuidado compartido es reciente (Ley 21.302 de 2021) y poco común (CIPER, reportajes sobre tuición). Revisar con datos del Poder Judicial.

## Tu casa: lo que vale y las contribuciones (D7b-3a, `economia.vivienda.comprar.valor_casa` e `impuestos_casa`, 2026-12-06)

| Dato | Fuente | En el juego |
|---|---|---|
| Índice de Precios de Vivienda del Banco Central (sale de compraventas reales del SII): +2,9 % en un año al primer trimestre de 2026 (casas 2,9 %, departamentos 3,0 %) | [Banco Central, IPV](https://www.bcentral.cl/contenido/-/detalle/C38Dndice-de-precios-de-vivienda-en-chile-metodologia-y-resultados-4); [The Clinic, 30-10-2026](https://www.theclinic.cl/2026/10/30/precio-de-las-viviendas-volvio-a-subir-informe-revela-aumento-de-3-durante-el-segundo-trimestre-de-este-ano/) | `alza_anual` 0,029 (en UF) |
| Cuánto cambia un año de otro | — | `variacion_anual` ±0,03 y `rango` ±5 %: **estimación** |
| Contribuciones: monto exento de las viviendas $61.711.570 (2.º semestre 2026, se reajusta cada semestre con el IPC); se pagan en 4 cuotas: abril, junio, septiembre y noviembre | [SII, reajustes y exenciones](https://www.sii.cl/ayudas/ayudas_por_servicios/2242-reajustes_exenciones-2468.html); [ChileAtiende](https://www.chileatiende.gob.cl/fichas/3229-pago-de-contribuciones-de-bienes-raices-en-sii) | `exento` 61.711.570, `meses` [4, 6, 9, 11] |
| Tasa 0,893 % sobre el avalúo afecto hasta $169.144.585 (1.º semestre 2026) y 1,042 % sobre lo que pasa | CNN Chile sobre el reavalúo 2026; SII | `tramos`: hasta 173.880.633 (el tope del 1.º semestre por el reajuste de 1,028 del 2.º, como el exento) al 0,893 %, sobre eso 1,042 % (**por verificar** la tasa del segundo tramo) |
| El avalúo fiscal es menor que el precio de mercado | — | `parte_avaluo` 0,45: **estimación** (no hay una cifra pública de la relación) |
| Desde 2027, la vivienda principal de quien tiene 65 años o más no paga contribuciones, sin tope de avalúo (Ley 21.850, publicada el 17-10-2026) | [Diario Constitucional](https://www.diarioconstitucional.cl/2026/08/08/se-elimina-contribuciones-a-la-vivienda-principal-de-mayores-de-65-anos/); [Carey](https://www.carey.cl/reforma-tributaria/beneficios-a-la-vivienda) | `exento_desde_edad` 65, solo si vives ahí. La declaración jurada al SII se supone hecha (**simplificación**) |
| La Tesorería envía los cupones y cobra lo que no se paga con reajustes e intereses | [ChileAtiende, cobranza judicial](https://www.chileatiende.gob.cl/fichas/4285-pagar-deudas-de-bienes-raices-en-cobranza-judicial) | Correo de `remitente.tesoreria` cada abril. La cobranza y el remate van en D7b-3d |

## La familia sigue cambiando (familia_crecer.json, F2b)

- Hermanos menores (`nuevo_hermano`, `hermano_papa`) 0,11 al año, con 2 años entre hermanos y la mamá hasta los 42: calibrado con el simulador para que la cantidad de hermanos menores se parezca a la de hermanos mayores (en una población estable, ser el menor es tan común como ser el mayor): ~45 % sin hermanos menores. ESTIMADO, igual que los hermanos mayores (falta la tabla de orden de nacimiento del INE).
- Pareja nueva de tu mamá o tu papá (`pareja_mama`, `pareja_papa`) 0,08 al año mientras eres menor y no están juntos: ESTIMADO. Con eso, ~1 de cada 4 vidas conoce a un padrastro o madrastra antes de los 18; un estudio de la UDD sobre familias reconstituidas en Chile da entre 18 % (quintil más rico) y 34 % (más pobre).
- Quedarse sin papás (`sin_papas`): sale solo de la mortalidad real de los papás. Con abuelos vivos, 73 % se va con su familia y 27 % a una residencia, como el cuidado alternativo de Mejor Niñez (73 % familias de acogida extensas); sin abuelos, a una residencia (los tíos todavía no existen en el juego).

## Arrendar tu casa (D7b-3b, `economia.vivienda.comprar.arrendar_casa`, 2026-12-06)

| Dato | Fuente | En el juego |
|---|---|---|
| El arriendo de tu casa sale del arriendo típico de su tipo en su comuna (la misma tabla de los avisos) | Ver "Dónde vives: comunas, viviendas y arriendo por aviso" de este archivo | `precios` [−5 %, 0, +10 %] sobre ese arriendo |
| Más caro, menos interesados | — | `postulantes_por_precio` [4, 3, 1]: **estimación** |
| Comisión del corredor de arriendos: medio mes de arriendo + IVA para cada parte | RE/MAX First (fuente comercial, la misma de los bocetos) | `comision_meses` 0,5, `impuesto_comision` 0,19 |
| Garantía de 1 o 2 meses | Práctica del mercado (el juego ya pide 1 mes al arrendar) | `garantia_meses` [1, 2] |
| Desahucio del arrendador en contratos mes a mes o indefinidos: 2 meses desde la notificación (judicial o por notario), más 1 mes por cada año completo de ocupación, máximo 6; un contrato a plazo fijo de hasta un año no se termina antes sin demanda | Ley 18.101 art. 3 y 4 ([BCN Ley Fácil](https://www.bcn.cl/portal/leyfacil/recurso/ley-de-arriendo); [ChileAtiende](https://www.chileatiende.gob.cl/fichas/76249/1/pdf)) | `aviso_meses` 2, `aviso_meses_por_ano` 1, `aviso_meses_maximo` 6; se va en lo que pase después entre el fin del contrato de 12 meses y el aviso. El costo del notario no se cobra todavía (**simplificación**) |
| Arriendo de viviendas DFL2 (hasta 140 m²) no paga impuesto a la renta por las dos primeras viviendas | [SII, asistente de arriendos](https://www.sii.cl/destacados/renta/2025/asistente_arriendo.html) | `exento_renta_hasta_m2` 140: se muestra "no paga". Las casas de más de 140 m² todavía no pagan renta en el juego (**simplificación**: falta el impuesto global complementario) |
| La referencia del arrendador anterior a veces no dice la verdad | — | `referencia_miente` 0,2: **estimación** |
| Morosidad de los postulantes: la misma de los roomies por aviso (25,2 % de adultos en DICOM) | Ver "Roomies desconocidos por aviso" de este archivo | El corredor la revisa; sin corredor no se ve |
| Edad de los postulantes | — | `edad_postulantes` [24, 60]: **estimación** |
| Algunos postulantes piden rebaja; si les ofreces quedarse al medio, a veces aceptan (idea 3 del rediseño, 07-12-2026) | — (en un arriendo se negocia, pero no hay estadística pública) | `pide_rebaja` 0,25, `rebaja` 0,05, `acepta_al_medio` 0,5: **estimaciones** |
| Un postulante a veces conoce a alguien de tu gente (idea 4) | — | `conocido_en_comun` 0,15: **estimación** |
| Arrendatario que deja de pagar (D7b-3b-2) | — | `no_paga` 0,08, `no_paga_peso_referencia` [0,5; 1; 2,5], `no_paga_desde_meses` [2, 10]: **estimación** del plan aprobado por Isaias (sin estadística pública) |
| Paga al cobrarle por escrito | — | `paga_al_cobrar` 0,3: **estimación** |
| Acepta pagar en cuotas | Decisión de Isaias (08-12-2026) | `acepta_cuotas` 0,5; `cuotas` 3: **estimación** |
| Abogado del juicio de arriendo | — | `abogado` $450.000: **estimación sin fuente** (cada abogado cobra distinto) |
| Juicio monitorio Ley 21.461 «Devuélveme mi casa»: requerimiento de pago (10 días corridos), lanzamiento con fuerza pública, restitución anticipada | Ley 21.461 (30-06-2022); ChileAtiende ficha 107794; Garrigues | `juicio_meses` [2, 4]: **estimación aprobada por Isaias** (la ley no fija cuánto dura en la práctica); la restitución anticipada acorta a la mitad lo que falta: **estimación** |
| Aviso copiado con tus fotos (idea 10): cobran la garantía antes de mostrar la casa | Bridec-PDI: 779 denuncias de arriendos falsos en 2022 (24horas); alertas de la PDI cada verano | `aviso_copiado` 0,03 por aviso: **estimación** del plan aprobado por Isaias (no hay tasa por aviso); `precio_copiado` 0,7 (30 % más barato): **estimación** |
| El arrendatario pide dejar el reajuste en la mitad (idea 13) | — (se negocia, sin estadística pública) | `reajuste_pide_medio` 0,25: **estimación** |
| Franja de lo que se arrienda en tu comuna (idea 1): el arriendo típico ±5 % | El mismo rango ±5 % del valor de tu casa, aprobado por Isaias el 06-12-2026 | **estimación** (código: `LifePresenter.BandHalf`) |
| Lo que te rinde tu casa (idea 5) se compara con el depósito a plazo del paquete | `ahorro.chile.deposito`, `tasa_real` de este archivo | Arriendo × 12 / valor de hoy |

## Vender tu casa (D7b-3c, `economia.vivienda.comprar.vender_casa`, 2026-12-10)

| Dato | Fuente | En el juego |
|---|---|---|
| El precio sale de lo que vale tu casa hoy (D7b-3a) | Ver "Valor de tu casa" de este archivo | `precios` [−5 %, 0, +5 %] |
| Tiempo en el mercado: unos 3 meses (88 días casas, 97 departamentos, RM) | REMAX Chile, informe 2.º trimestre 2026 | `meses_ofertas` [2, 3, 5] con corredor (el del medio = 3 meses); `meses_sin_corredor` 1: **estimación** |
| Más caro, menos ofertas; visitas que piden al mes (idea 1) | — | `ofertas_por_precio` [3, 2, 1], `visitas_por_precio` [8, 5, 2] ±1 cada mes: **estimación** |
| La mitad de los compradores ofrece entre 3 % y 8 % menos | — (se negocia, sin estadística pública) | `ofrece_menos` 0,5, `rebaja` [0,03; 0,08]: **estimación aprobada por Isaias (10-12-2026)**; `acepta_al_medio` 0,5: **estimación** |
| La venta se cae si no aprueban el crédito del comprador: 15 % de las veces | — | `preaprobado` 0,5; `se_cae` 0,2 sin preaprobación y `se_cae_preaprobado` 0,1 (en promedio 15 %): **estimación aprobada por Isaias (10-12-2026)** |
| Promesa de compraventa con multa (cláusula penal) si alguien se arrepiente | Código Civil art. 1554 (promesa) y 1535 (cláusula penal) | `multa` 0,1 del precio: **estimación** (cada promesa fija la suya) |
| Pasos: promesa en notaría, crédito del comprador (tasación y aprobación), escritura e inscripción en el Conservador | Práctica notarial; ChileAtiende "Compraventa de una propiedad" | `pasos` promesa 1 mes, crédito 2 meses, escritura 1 mes: **estimación** |
| Comisión del corredor que paga quien vende: 2 % + IVA | RE/MAX First, 2x3.cl (fuentes comerciales) | `comision` 0,02, `impuesto_comision` 0,19 |
| Pagar el crédito hipotecario antes: el banco puede cobrar hasta 1,5 meses de interés (créditos de hasta UF 5.000) | Ley 18.010 art. 10 | `prepago_meses_interes` 1,5 (se cobra también sobre UF 5.000: **simplificación**) |
| La ganancia al vender una vivienda es exenta hasta 8.000 UF; sobre eso, impuesto único del 10 % (opcional) | Ley 20.780; SII Oficio 481 de 2015 | `ganancia_exenta` 8.000, `impuesto_ganancia` 0,1. La ganancia se mide en UF (el juego no suma mejoras) |
| Te ofrecen comprar tu casa sin publicarla (idea 9) | — | `oferta_sin_publicar` 0,03 al año, `precio_sin_publicar` [−8 %, +2 %]: **estimación** |
| La app sugiere bajar el precio (idea 4) | Portales inmobiliarios (marca "bajó de precio") | `sugiere_bajar_meses` 2: **estimación** |
| Casas parecidas vendidas cerca (idea 2) | El rango ±5 % del valor de tu casa | 3 ventas en los últimos meses dentro del rango: **estimación** (no hay registro público por comuna en el juego) |

## Si dejas de pagar tu casa: cobranza, demanda y remate (D7b-3d, `economia.vivienda.comprar.remate_casa`, 2026-12-12)

| Dato | Fuente | En el juego |
|---|---|---|
| Con dividendos atrasados te llama cobranza del banco | Práctica de los bancos (cobranza prejudicial) | `meses_cobranza` 2: **estimación** |
| El banco demanda con el juicio especial hipotecario: un receptor te requiere de pago y solo te puedes oponer por pago, prescripción o un título que no obliga | Ley General de Bancos (DFL 3 de 1997), art. 103 | `meses_demanda` 6 (al 6.º dividendo sin pagar): **estimación aprobada por Isaias (12-12-2026)** |
| El banco solo cobra los dividendos impagos (no todo el crédito) | Corte Suprema, Rol 54.926-2024 | Lo que cobra el juicio = dividendos sin pagar + mora + costas |
| Si no abres, el receptor deja la notificación igual | Código de Procedimiento Civil, art. 44 | Opción «No abro la puerta»: la demanda sigue |
| El mínimo del primer remate cubre lo que se debe | Ley General de Bancos, art. 104 | Mínimo = saldo del crédito + mora + costas |
| De la demanda al remate pasan meses (no hay estadística pública de duración) | — | `meses_remate` [6, 12]: **estimación aprobada por Isaias (12-12-2026)** |
| El aviso del remate se publica antes (el primero al menos 15 días antes) | Código de Procedimiento Civil, art. 489 | `meses_aviso` 1 |
| Remate por videoconferencia; los postores dejan una garantía (10 % con vale vista) | Ley 21.394; Acta 263-2021 de la Corte Suprema | Momento «Hoy rematan tu casa por videollamada»: puedes mirar, no pujar |
| Interés por mora sobre los dividendos atrasados | Ley 18.010 (interés máximo convencional como tope) | `mora_mensual` 0,015 (1,5 % al mes): **estimación aprobada por Isaias (12-12-2026)** |
| Costas del juicio | — | `costas` 0,02 del saldo: **estimación aprobada por Isaias (12-12-2026)** |
| Lo que se paga en el remate | — | Entre el mínimo y `tope_precio` 0,9 del valor de tu casa: **estimación aprobada por Isaias (12-12-2026)** |
| Remate desierto: se puede pedir uno nuevo con el mínimo rebajado hasta un tercio; después el acreedor puede quedarse con el bien | Código de Procedimiento Civil, arts. 499 y 500 | `desierto` 0,25 (1 de 4: **estimación aprobada por Isaias, 12-12-2026**), `rebaja_desierto` 1/3, `meses_nuevo_remate` 2 (**estimación**), `desiertos_para_banco` 2 |
| Con el precio se paga al banco; el sobrante es tuyo y lo que falta lo sigues debiendo | Código Civil, arts. 2469 y 2465 (prenda general de los acreedores) | Sobrante a tu cuenta; saldo queda como deuda |
| Entregas la casa después del remate | — | `meses_entrega` 1: **estimación** (en la vida real puede haber lanzamiento con la fuerza pública) |
| Edad de quien llama de cobranza y del receptor | — | `edad_funcionarios` [28, 62]: **estimación** |

### Salidas del remate: repactar, seguro de cesantía y pedirle plata a tu gente (D7b-3d-3, ideas 2, 3 y 7, 2026-12-21)

| Dato | Fuente | En el juego |
|---|---|---|
| Los bancos reprograman dividendos atrasados, a veces alargando el crédito (casos de hasta 20 años más); no están obligados | DF (Banco de Chile, reprogramación de dividendos, 2020); Cámara de Diputados (deudores de BancoEstado, 16-04-2024); DS de beneficios a deudores habitacionales 2023 (BCN 1193350) | `repactar.anos_extra` [0, 5, 10]. Lo atrasado y (con demanda) la mora y las costas quedan dentro del crédito, a la misma tasa |
| Probabilidad de que el banco acepte | — | `acepta` 0,6 y `acepta_demandado` 0,35: **estimación** (no hay estadística pública) |
| El banco pide ingresos para repactar | Práctica de los bancos | `con_trabajo` true |
| Edad máxima al terminar de pagar un crédito hipotecario | Práctica común de los bancos (por el seguro de desgravamen) | `edad_maxima_fin` 80: **estimación** |
| Una repactación por año | — | `meses_entre` 12: **estimación** |
| Seguro de desempleo del crédito hipotecario: paga hasta 6 dividendos por evento | Banco Falabella, información mínima del seguro de cesantía e incapacidad temporal hipotecario; Minvu (subsidiados: 6 meses de dividendo) | `seguro_cesantia.dividendos` 6 |
| Carencia de 90 días | BancoEstado, seguro de desempleo para trabajador dependiente asociado a créditos hipotecarios no subsidiados | `carencia_meses` 3 |
| Solo para trabajador dependiente despedido (no renuncia), con meses en la misma pega | Pólizas de BancoEstado y bancos privados (180 días con el mismo empleador) | `meses_en_pega` 6; `marcas` = las del despido sin culpa (`despedido_necesidades`, `despedido_quiebra`) |
| Prima mensual, cobrada con el dividendo | BancoEstado (prima mensual en el dividendo); Falabella (tasa por mil sobre el crédito, sin cifra publicada encontrada) | `prima` 0,015 del dividendo: **estimación** |
| Pedirle plata a tu familia o a un amigo | — | Presta con cariño ≥ 60 y confianza ≥ 50, hasta 6 meses de lo que gana (madre, padre, pareja) o 2 (amigo): **estimación**. Lo que gana: su sueldo, o el sueldo mediano del país si trabaja sin una pega del juego; si está jubilada, su pensión o el sueldo mediano (como en `ayuda_pie`); nada si no trabaja ni está jubilada |

## Pensión de alimentos (familia_crecer.json, F2d)

- `pension_fijada` 0,5 al año mientras vives solo con tu mamá y tu papá vive: ESTIMADO (no hay dato de cuántas separaciones llegan a una pensión fijada por el tribunal).
- `pension_no_llego` 0,24 al año: calibrado con el simulador para que ~84 % de las vidas con pensión fijada vivan al menos un mes sin pago, la cifra de adeudamiento de las pensiones decretadas que citan el Poder Judicial y el Ministerio de la Mujer (estudio de 2024 en Dialnet). Registro Nacional de Deudores de Pensiones de Alimentos (Ley 21.389): más de 112 mil deudores en 2023, 97 % hombres; impide sacar licencia de conducir y pasaporte y retiene la devolución de impuestos (ChileAtiende).
- Duración: hasta los 21, o 28 si estudia; mínimo 40 % del ingreso mínimo por un hijo y 30 % por cada uno si son dos o más (Ley 14.908).

## P4b: dónde se nace (Al azar con la probabilidad real de nacer ahí, 06-12-2026)

| Dato | Fuente | Uso |
|---|---|---|
| Tasa de natalidad 2023 por cada 1.000 habitantes: Puente Alto 7,17; La Pintana 9,26; Maipú 6,59; Las Condes 8,15 | DEIS, Minsal, vía los Reportes Comunales de la Biblioteca del Congreso Nacional ([Puente Alto](https://www.bcn.cl/siit/reportescomunales/comunas_v.html?idcom=13201), [La Pintana](https://www.bcn.cl/siit/reportescomunales/comunas_v.html?idcom=13112), [Maipú](https://www.bcn.cl/siit/reportescomunales/comunas_v.html?idcom=13119), [Las Condes](https://www.bcn.cl/siit/reportescomunales/comunas_v.html?idcom=13114)) | `peso_nacimiento` de cada comuna = nacimientos al año = tasa × población del Censo 2024 / 1.000: Puente Alto 4.073, La Pintana 1.624, Maipú 3.319, Las Condes 2.413. Antes se usaba la población; ahora pesa lo que de verdad nace en cada comuna (La Pintana tiene más hijos por mujer y sube de 11 % a 14 % de los nacimientos). **Aproximado:** la tasa del DEIS usa la población proyectada del INE, no la del censo; confirmar con los nacidos vivos por comuna del Anuario de Estadísticas Vitales 2023 del INE (tabulados) |
| Nacidos vivos en Chile 2023: 174.057 | INE, Estadísticas Vitales, [comunicado del 27-05-2026](https://www.ine.gob.cl/sala-de-prensa/prensa/general/noticia/2026/05/27/estad%C3%ADsticas-vitales-cifras-provisionales-2025-confirman-que-los-nacimientos-en-chile-disminuyeron-un-46-9-en-32-a%C3%B1os) | Referencia. Isaias eligió el 06-12-2026 que Al azar reparta mitad y mitad entre Chile y Argentina (`al_azar_del_jugador`) |

Flechazo también usa `peso_nacimiento` para repartir dónde viven las personas que aparecen: con nacimientos en vez de población cambia poco (las comunas tienen tasas parecidas).
## Hermanastros (familia_al_nacer: pareja_con_hijos, hijos_de_la_pareja; F2e)

- `pareja_con_hijos` 0,5 y `hijos_de_la_pareja` [65, 35] (uno o dos): ESTIMADO. A los 30-45 años la mayoría de los adultos ya tiene hijos, y quienes rehacen su vida después de separarse suelen traerlos; falta un dato oficial de cuántas familias reconstituidas tienen hijos de los dos lados. Los hijos los tuvo entre los 20 y los 35 años.
## Remedios con precio (D8-E1c, idea 29, 2026-12-06, `salud/remedios.json` y `comunas` de `salud/lugares.json`)

Precios de la caja en pesos chilenos. Las páginas de las farmacias no dicen la fecha del precio: se tomaron en diciembre de 2026 desde los resultados del buscador.

- **Paracetamol 500 mg, 16 comprimidos.** Bioequivalente: $1.399 en Salcobrand (https://salcobrand.cl/products/paracetamol-b-500-mg-16-comprimidos). El más barato del estudio del Sernac (precios de abril a agosto de 2022, publicado en 2023) fue $360 en una farmacia de bajo costo; se usa como precio de la farmacia popular (https://www.latercera.com/servicios/noticia/hasta-25000-mas-caro-revisa-las-diferencias-de-precios-en-los-medicamentos-mas-usados/RZO5WHDZIVDA7PHDZU3NQSG2RI/). **Estimación:** de marca $3.490 (no se encontró el precio de Kitadol o Panadol en la misma caja).
- **Ibuprofeno 600 mg, 20 comprimidos.** Bioequivalente: $3.199 en Salcobrand (https://salcobrand.cl/products/opko-ibuprofeno-b-600mg-20-comprimidos). **Estimaciones:** de marca $5.990 y farmacia popular $1.100 (un tercio del bioequivalente).
- **Ketoprofeno 150 mg de liberación prolongada, 10 comprimidos.** Bioequivalente (Dolostat BI): $16.599; de marca (Profenid): $21.999, los dos en Salcobrand (https://salcobrand.cl/t/medicamentos/dolor-fiebre-y-antiflamatorios/antiinflamatorio/ketoprofeno). **Estimación:** farmacia popular $5.500 (un tercio del bioequivalente).
- **Sertralina 50 mg, 30 comprimidos.** Bioequivalente: $3.499 en Salcobrand (https://salcobrand.cl/products/sertralina-b-50mg-30-comprimidos-recubiertos). De marca (Altruline): $35.990 en un listado de precios sin fecha (https://web.zurich.cl/collahuasi/pdf/form_bioeq_colla.pdf). **Estimación:** farmacia popular $1.500.
- **Zopiclona 7,5 mg, 30 comprimidos.** Bioequivalente: entre $1.115 y $6.290 en el estudio del Sernac de 2023 (https://www.sernac.cl/portal/619/w3-article-70603.html); se usa $6.290 para una cadena y $1.115 para la farmacia popular. **Estimación:** de marca $12.990.
- **Farmacia popular.** Puente Alto tiene la suya (Farmacia Solidaria, Balmaceda 265); las farmacias populares venden con receta y carnet, y sus precios pueden ser hasta 20 veces más bajos (T13, https://www.t13.cl/noticia/nacional/estas-son-comunas-farmacias-populares-y-planean-hacerlo). Las otras comunas del paquete quedan sin farmacia popular hasta confirmar la suya. Los requisitos cambian por comuna (en algunas hay que inscribirse antes): el juego pide solo vivir en la comuna.
- **Gratis en el consultorio.** **Estimación:** el paracetamol, el ibuprofeno y la sertralina se entregan en la farmacia del Cesfam a quien se atiende ahí (arsenal de la atención primaria); el ketoprofeno y la zopiclona no, y se compran. Por confirmar con el arsenal farmacológico vigente.
- **Lo que hace el remedio.** **Estimación:** tomarlo devuelve 3 puntos de salud (la enfermedad pasa más rápido y duele menos). El bioequivalente sirve igual que el de marca (así lo exige el ISP para llamarlo bioequivalente); el juego no les da efectos distintos.
- La gastroenteritis no tiene remedio con precio: se trata con líquido y reposo.

## La noche (D8-E2a, 2026-12-06, campo `noche` de country.json y `events/noche.json`)

Lo que pasa de vuelta a la casa después de salir. Bocetos aprobados por Isaias el 06-12-2026.

- **Cuánto pasa en Chile.** ENUSC 2024 (INE y Subsecretaría de Prevención del Delito): en un año, 7 % de los hogares sufrió un hurto y 3,5 % un robo con violencia o intimidación. Se roban unos 500 mil celulares al año y solo la mitad se bloquea (PDI y Subtel en la prensa). La PDI ve más robos de celular entre las 16:00 y las 19:59, pero la calle sola de madrugada es la que más asusta.
- **Cada cuánto te invita el grupo.** **Cifra del juego:** 40 % al año de base (el doble si tienes carrete en tu horario, más si eres de los que sale), con 13 semanas como mínimo entre una invitación y otra. Entre los 18 y los 25 años son unas 5 invitaciones que detienen el tiempo; las noches de tu horario cuentan aparte, sin detenerlo. SENDA 2024: 34,6 % de los chilenos tomó alcohol en el último mes; entre los de 19 a 24 años que toman, 52,4 % se curó alguna vez en el mes.
- **Riesgo por noche de cada vuelta.** **Estimación:** no hay una cifra oficial por noche ni por forma de volver. El 14-12-2026 se dividió por cuatro (Isaias lo aprobó): con la cifra anterior, a quien salía una noche por semana y volvía en micro le robaban cerca de 28 % al año (200 vidas del simulador: unos 16 robos o asaltos por cada 100 años entre los 18 y los 25, y 6 a 9 robos en una vida de 40 años), muy lejos del 2,5 % por persona al año que dan los 500 mil celulares robados al año. Ahora quien sale una noche por semana en micro queda cerca de 7 % al año por la noche (unos 9 % con el robo de día), caminando cerca de 16 % y en Cabify cerca de 2 %. Hurto: Cabify 0,025 %, micro 0,1 %, caminar 0,2 %. Asalto: 0,0125 %, 0,0375 % y 0,125 %. Caída (sin cambio): micro 0,1 % y caminar 0,3 %. Quedarse donde un amigo no tiene riesgo. Quedarse hasta que cierran lo multiplica por 1,5 (más tarde y más alcohol).
- **La foto del carrete (D8-E2d-2).** Que la empresa mire las redes sí tiene fuente: el 70 % de los empleadores revisa las redes de quien postula y el 57 % encontró algo que lo hizo no contratar (CareerBuilder y The Harris Poll, 2018); por eso la foto para "Todos" entra a tu huella, como las demás fotos de fiesta. **Estimación:** cuánto respeto te pierde tu jefe o jefa al ver la foto (3 puntos de 100, `NightRules.BossRespectLoss`): no hay cifra; se eligió chico, para que se note pero no te cueste la pega por una sola foto.
- **Después del robo (D8-E2d-3).** "Cambié de número" es una estafa conocida: con tus chats abiertos, el ladrón le pide plata a tu gente haciéndose pasar por ti, y avisar a tiempo la frena. Que el que vende un celular robado comete receptación sale del Código Penal (art. 456 bis A). **Estimación:** que un celular robado aparezca a la venta donde lo ves (semilla con fuerza 2: cerca de 1 de cada 5 en el año siguiente), recuperarlo con Carabineros (30 %), recuperarlo si te juntas tú (50 %) y que el vendedor te asalte si no lo recuperas (30 %): no hay cifras oficiales de esto. El monto que le piden a tu amigo es el mismo que a tu mamá (`familia`).
- **Fotos filtradas y rumor (D8-E2d-3b).** Instante avisa cuando alguien entra a tu cuenta desde otro celular, como los avisos de seguridad de Google e Instagram; suplantar a alguien con sus fotos se denuncia en la PDI. **Estimación:** que entren a tu Instante solo si tu celular no tenía clave (la semilla despierta casi seguro en las semanas siguientes), que la cuenta falsa aparezca si no cambias la clave (semilla de fuerza 60) y cuánto respeto te pierde cada colega con el rumor si no lo aclaras (4 puntos de 100, `NightRules.RumorRespectLoss`): no hay cifras de esto.
- **Choque manejando con alcohol.** CONASET: el alcohol está en 7,5 % de los siniestros de tránsito (2016-2025). **Estimación:** 0,4 % por noche que vuelves manejando después de tomar. Solo puede elegirlo quien tiene auto (marca `tiene_auto`, que pondrá el módulo de autos).
- **Precios.** Micro nocturna de Red: $795 (servicios de 00:00 a 05:00, con parada donde le pidas). Cabify en Santiago: $550 de base, $440 por kilómetro y $85 por minuto (tarifa publicada, mínimo $1.450); **estimación:** $3.700 para unos 5 km dentro de la comuna. El bar: $10.000 si te quedas hasta que cierran (como `accion.barrio.bar.tomar`) y **estimación** $5.000 si vas un rato.
- **Lo que te quitan.** **Estimación:** en un asalto o un hurto de billetera se llevan $20.000 en efectivo, si los tienes.
- **La causa en la consulta.** **Estimación:** salir 8 noches o más en el mes multiplica por 1,5 el riesgo de insomnio (`causa.noches_afuera`).
- **La denuncia.** Se puede hacer en la Comisaría Virtual de Carabineros o en una comisaría. Por pedido de Isaias, el juego solo anota si la pusiste: el panel de la denuncia y sus consecuencias los pone el módulo de justicia.

## El robo que te deja sin nada (D8-E2b, 2026-12-07, `fraude` en `noche` de country.json)

Lo que pasa si te roban el celular y entran a tus apps. Bocetos aprobados por Isaias el 06-12-2026 ("sigamos como dice la ley real").

- **La ley.** Ley 20.009 sobre fraudes con medios de pago, con la reforma de la Ley 21.673 (Diario Oficial, 30-05-2024): el banco debe devolver o anular lo que no reconoces hasta un umbral de 35 UF (el reglamento puede fijarlo entre 15 y 35 UF; mientras tanto rigen 35 UF), en 10 días hábiles desde el reclamo; el resto también, salvo que tenga antecedentes de dolo o culpa grave del usuario: entonces pide al Juzgado de Policía Local suspender la devolución (art. 5 bis) y el juez decide. El art. 5 ter fija casos en que se presume la culpa grave; la carga de probarla sigue en el banco (Corte Suprema, Rol 18.161-2024). En el juego los plazos van "en el mes" (regla de tiempo sin días).
- **Lo que no cubre esa ley.** La plata de tus acciones en una corredora y la que le sacan a tu familia no son de tu medio de pago: el juego no las devuelve.
- **El seguro del banco contra fraude no existe.** La CMF prohibió vender 39 de esos seguros porque el banco ya está obligado por ley. Lo que sí se vende es el seguro contra asaltos en la calle o el cajero (UF 0,08 a 0,21 al mes, Apoyo Integral): **estimación** $8.300 al mes.
- **Seguro del celular.** Movistar 2022: $13.590 al mes y deducible de $155.990 (ejemplo de un plan). Que sin denuncia no pague es la condición habitual de estas pólizas (**estimación**: cada compañía tiene la suya).
- **Probabilidad de que entren a tus apps.** **Estimación:** no hay cifra oficial. 50 % si te falta el bloqueo o tienes las claves en el celular; 5 % con bloqueo y claves fuera. Expertos dicen que vacían una cuenta en menos de 30 minutos; el SERNAC recibió 19.834 reclamos por fraudes financieros en 2024.
- **Lo que se llevan.** **Estimación:** una transferencia de hasta $480.000, un crédito de consumo preaprobado de $2.000.000 en 36 cuotas (si tu banco te lo da con tu sueldo), todas tus acciones si no tienes segunda clave, y $150.000 que le piden a tu mamá. Si bloqueaste al tiro, solo la primera transferencia.
- **El juicio.** **Estimación:** el abogado cobra $450.000. **Regla del juego:** con abogado y al menos uno de los dos cuidados (bloqueo o claves fuera), el banco no prueba la culpa grave y te devuelven todo; si no, pierdes y devuelves también lo que te habían devuelto (en 2026 una corte obligó a una persona a devolverle al banco las 35 UF, Corte de Santiago Rol 3165-2026). Aceptar lo que dice el banco te deja con lo devuelto y la deuda.

## Tiempo libre (12-12-2026)

- **Cuánto tiempo libre tiene la gente.** ENUT 2023 (INE, síntesis de resultados): ocio y vida social 3 h 08 min al día las mujeres y 3 h 34 min los hombres; las personas ocupadas hacen además trabajo no remunerado (casa y cuidados) 4 h 49 min al día las mujeres y 2 h 53 min los hombres. **Regla del juego (estimación):** un "tiempo libre" es una salida o una tarde para ti; un mes sin nada encima tiene 16 y lo más son 12. Lo que se lleva cada cosa (`tiempo_libre.causas` en `country.json`) está calibrado para que, con pega y casa propia, queden 3 a 5 al mes, y con hijos chicos 1 a 2, como dice la ENUT: más trabajo no remunerado, menos ocio.
- **La pega.** Ley 21.561 (40 horas): la jornada baja a 44 horas en 2024 y a 42 en abril de 2026. **Estimación:** se lleva 8 tiempos libres al mes.
- **Ayuda en la casa.** Trabajadora de casa particular (Ley 20.786): sueldo mínimo $539.000 al mes en 2026 (Ley 21.751) para jornada completa; por días o por horas se paga en proporción, con contrato y cotizaciones (seguro de cesantía 3 %, indemnización a todo evento 4,11 %, SIS y seguro de accidentes; cerca de 9,5 % sobre el sueldo). **Estimación con el mínimo legal:** un día a la semana (8 horas de 42) ≈ $102.700 + cotizaciones ≈ $112.000 al mes; media jornada ≈ $269.500 + cotizaciones ≈ $295.000. En el mercado suele pagarse más que el mínimo.
- **Súper a domicilio.** Los supermercados grandes cobran despacho por compra (Lider: gratis sobre $19.990 en la RM en promociones; el despacho normal va de unos $2.990 a $4.990). **Estimación:** dos compras al mes con despacho de $3.990 = $7.980.

## MiTubo, ver videos (parte 1, 2026-12-11, `mitubo` en `economia` de country.json y `packs/base/mitubo/`)

- **Edad.** Cuenta desde 13 años (condiciones de las apps de videos, acordado con Isaias el 09-12-2026); pagar en la app desde 18.
- **Apoyo.** Al creador le llega el 70 % de un Super Chat o Super Thanks (ayuda de YouTube). Montos de $1.000, $2.000 y $5.000: **estimación** (los montos chicos que ofrecen esas apps en pesos chilenos).
- **Quién tiene canal.** **Estimación:** 12 % de los menores de 25, 6 % hasta 40, 3 % hasta 60, 1 % después; no hay cifra pública para Chile.
- **Cómo crece un video.** **Estimación:** junta sus vistas en 4 semanas; me gusta 2-6 % de las vistas, comentarios 0,3-1 %, un suscriptor por cada 100 vistas; sube un video cada 5 semanas más o menos.
- **Canales chicos.** Bärtl (2018): el 3 % de los canales se lleva el 85 % de las vistas; por eso los canales de tu gente parten con 8 a 2.500 suscriptores, casi todos cerca de lo mínimo.

## Vitrina parte 3: control parental y dejar las redes (16-12-2026)

- `ley.edad_consentimiento_datos` = 14: la Ley 21.719 de datos personales (2024, art. 16 quáter) pide el consentimiento de los papás para tratar los datos de menores de 14 años; desde los 14 el adolescente consiente por sí mismo (salvo datos sensibles). Google usa la misma edad en Chile para que alguien maneje su propia cuenta (support.google.com/accounts/answer/1350409). Antes de esa edad, el control parental (Family Link) puede pedir permiso para cada descarga.
- Qué mamás y papás activan "pedir permiso para descargar": **estimación** (responsabilidad 60 o más, `AppStoreRules.StrictParent`); no hay cifras públicas. Que digan que sí (0,3 + amabilidad / 200, más lo que suma cómo se lo pides) también es **estimación**.
- `tiempo.sin_redes` (un tiempo libre más al mes al borrar Instante o MiTubo) y el ánimo del momento "un mes sin": Allcott, Braghieri, Eichmeyer y Gentzkow (2020), "The Welfare Effects of Social Media", American Economic Review 110(3): 629-676. Quienes dejaron Facebook cuatro semanas ganaron cerca de una hora al día, pasaron más tiempo con su gente en persona, se sintieron algo mejor y supieron menos de las noticias. Cuánto ánimo da en el juego es **estimación**.

- App falsa del banco en Vitrina (`app.banco_falso`, `probabilidad_anual` 0,12): la CMF publicó en 2026 varias alertas al público por apps falsas en Google Play que se hacen pasar por bancos y entidades fiscalizadas para robar claves (cmfchile.cl, sección "Alertas"). Cuántas veces al año aparece una en tu tienda es **estimación**. Si le das tu clave, se lleva lo mismo que el robo de cuenta de la noche (`fraude`). Que el banco pueda no devolverte la plata si diste tu clave sale de la Ley 20.009 (modificada por la Ley 21.234): el banco puede alegar culpa grave del cliente; en el juego todavía no se modela la devolución (queda la marca de la denuncia para el módulo de Justicia).
- Permisos de Instante y la casa sola (`probabilidad_por` 0,6 en `evento.nace.casa_sola` si no le diste la ubicación): las fotos con ubicación dicen dónde estás y que tu casa está sola; cuánto baja el riesgo es **estimación**.

## Terapia con psicóloga (D8-4a y 4b, 21-12-2026, `salud/terapia.json`, `events/salud_terapia.json`, causas de la depresión en `salud/ficha.json` de base)

- GES 34, depresión desde los 15 años: atención por especialista dentro de 30 días (en el juego, "dentro del mes") y copago del 20 %: $2.440 al mes en la depresión moderada (cartilla GES 2025, Superintendencia de Salud). https://www.superdesalud.gob.cl/orientacion-en-salud/garantias-explicitas-en-salud-ges/
- Ley Karin (Ley 21.643, 2024): acoso y violencia en el trabajo. La psicóloga la nombra si la causa es tu pega; solo deja la marca `ley_karin.sabe` para el módulo de justicia.
- Lo que te protege de volver a tener depresión (causa `causa.aprendio_terapia`, por 0,64): Biesheuvel-Leliefeld y otros (2015), "Effectiveness of psychological interventions in preventing recurrence of depressive disorder", Journal of Affective Disorders 174: 400-410. Las terapias psicológicas bajan el riesgo de recaída (riesgo relativo 0,64).
- No moverse (causa `causa.sedentarismo`, por 1,2): Schuch y otros (2018), "Physical Activity and Incident Depression", American Journal of Psychiatry 175(7): 631-648. Más actividad física baja la probabilidad de depresión (razón de odds 0,83; 1 / 0,83 ≈ 1,2).

- La tristeza que dura trae la depresión (causas `causa.tristeza` y `causa.tristeza_larga`, desde `jugador.meses_triste`): Cuijpers y Smit (2004), "Subthreshold depressive disorder: incidence of major depression", Acta Psychiatrica Scandinavica 109: 325-331. Quien anda con síntomas depresivos sin llegar al diagnóstico tiene varias veces más riesgo de llegar a una depresión mayor.

**ESTIMACIONES (por confirmar):**
- Sesión de psicólogo con bono Fonasa en libre elección: ~$20.610 (arancel MLE 2025, nivel 3, por confirmar). Particular: ~$35.000 la sesión (comparadores de precios 2026, rango $25.000-45.000).
- Sesiones al mes: GES 2 (cupos del Cesfam), bono y particular 4. Cuánto avanza cada sesión (6 de 100), cuánto frena cada causa que sigue (2) y cuánto suma contarle a tu gente (1): estimación para que una terapia dure entre 6 meses y un año, como en las guías.
- Cuánto sube la depresión con la tristeza (×3 con 3 meses tristes, ×6 con 6), el umbral de felicidad 35 y que el aviso salga desde 2 meses: estimación a partir de Cuijpers y Smit (2004).
- Edad de las psicólogas (27 a 55 años) y la nota de sus pacientes (de 3 a 5 estrellas según su amabilidad): estimación.

## Embarazo y fertilidad (D8-5a, 23-12-2026, `packs/base/salud/fertilidad.json`, `packs/base/events/familia.json`)

La biología va en el paquete base porque es igual en todos los países; la ley (aborto) sale de `ley.aborto` de cada país.

- Probabilidad de embarazo por mes según la edad de quien se embaraza (`por_mes`): 25-30 % entre los 20 y los primeros 30, menos de 10 % a los 40 (ACOG, Female Age-Related Fertility Decline, 2014/2022) y Dunson y otros (2002), "Changes with age in the level and duration of fertility in the menstrual cycle", Human Reproduction 17(5): 1399-1403.
- Pérdida del embarazo según la edad (`perdida`): Magnus y otros (2019), "Role of maternal age and pregnancy history in risk of miscarriage", BMJ 364: l869 (Noruega, 421.201 embarazos): 10-11 % entre los 20 y los 34, 17 % a los 35-39, 33 % a los 40-44, 53 % desde los 45.
- Una de cada seis personas tiene infertilidad en su vida (`infertil` 0,17): OMS, Infertility prevalence estimates 1990-2021 (2023).
- Interrumpir el embarazo: Chile, tres causales (Ley 21.030), así que la carta ofrece tenerlo o darlo en adopción; Argentina, a pedido hasta la semana 14 (Ley 27.610).
- Condón con uso típico: 13 de cada 100 parejas quedan embarazadas en un año (2 con uso perfecto): CDC, "Contraceptive Effectiveness in the United States". Por eso, con condón, una sola noche no trae embarazo en el juego.
- Orden de los apellidos: en Chile lo eligen los dos y vale para todos sus hijos en común (Ley 21.334, 2021, vigente desde 2022); en Argentina, por acuerdo, y si no hay acuerdo por sorteo (Código Civil y Comercial, art. 64).
- Contagios que la médica nombra: clamidia (la más común), gonorrea y sífilis, con atención gratuita de ITS en la red pública de Chile (Minsal, Programa Nacional de Prevención y Control del VIH/SIDA e ITS).
- Depresión después de una pérdida (`causa.perdida_embarazo`): Farren y otros (2016), "Post-traumatic stress, anxiety and depression following miscarriage or ectopic pregnancy", BMJ Open 6: e011864.

**ESTIMACIONES (por confirmar):**
- Que el método falle en un año en una pareja estable (`falla_metodo_anual` 0,04): mezcla de métodos con uso típico (CDC: pastillas 7 %, condón 13 %, DIU menos de 1 %); falta el dato de qué métodos usan las parejas en Chile.
- Cuánto baja cada mes la probabilidad en una pareja con dificultad (`factor_infertil` 0,1), cuánto sube la depresión tras una pérdida (×2 por medio año) y qué decide tu pareja cuando dices "tú decides" (más amable y más estable, más ganas de tenerlo).
- Lo que quiere tu pareja al hablar de tener hijos: según su personalidad, sus hijos y su edad, con algo de azar propio de esa persona.
- Una noche sin cuidarse trae un cuarto de la probabilidad de un mes (`una_noche` 0,25): un mes suele tener varias relaciones y solo algunos días son fértiles.
- Probabilidad de contagio en las 8 semanas después de una noche sin condón con alguien nuevo: clamidia 2,5 %, gonorrea 0,5 %, sífilis 0,3 % (en el juego: `probabilidad_anual` 0,0152, 0,0032 y 0,0019, multiplicadas ×10 por `causa.sin_condon`). Sale de cuánta gente joven tiene cada una y cuánto se contagia en una relación; falta el dato chileno por edad (ENS no lo mide).
- El condón en el almacén de la esquina: $2.500 (caja chica).

### Tratamientos de fertilidad (D8-5b, 25-12-2026, `salud/fertilidad.json`, `events/salud_fertilidad.json`)

- Programa de Fonasa: baja complejidad (inseminación) y alta complejidad (in vitro), copago $0 en la red pública y Bono PAD a precio fijo en clínicas en convenio (ChileAtiende, ficha 23778, junio 2025).
- Dónde está la causa en las parejas con dificultad: cerca de un tercio en la mujer, un tercio en el hombre y el resto en los dos o sin causa clara (OMS).

**ESTIMACIONES (por confirmar):**
- Espera del hospital público: 12 meses. Bono PAD: $1.750.000 por intento (el boceto decía $1,5-2 millones). Clínica particular: $5.000.000 por intento ($4-6 millones según comparadores 2026 y prensa 2025).
- Probabilidad de embarazo por intento según la edad: in vitro 40 % hasta los 34, 31 % a los 35-37, 20 % a los 38-40, 10 % a los 41-42, 3 % hasta los 45; inseminación 15 %, 11 %, 8 %, 4 % y 1 % (órdenes de magnitud de los registros SART de Estados Unidos y ESHRE de Europa; falta el registro chileno).
- Reparto exacto de los hallazgos: 35 % óvulos, 30 % semen, 20 % los dos, 15 % sin causa.
- Tope de edad del programa de Fonasa: falta confirmarlo; hoy el juego no pone tope.

### Dos mamás con donante y dos papás (D8-5b-2, 26-12-2026)

- Dos mamás: la Ley 21.400 (matrimonio igualitario, 2022) reconoce a las dos como mamás del hijo nacido con técnicas de reproducción asistida.
- Fonasa: el programa del hospital público (MAI) no incluye a parejas de dos mujeres; a una pareja la derivaron a "Fonasa PAD con espermio donación". En febrero de 2026 la Corte Suprema ordenó a Fonasa estudiar su ingreso al programa institucional (Diario Constitucional, 05-02-2026; El Mostrador, 03-02-2026). Por eso el juego da a dos mamás el Bono PAD con donante y las clínicas, no el hospital público.
- Dos papás: en Chile la gestación subrogada no tiene ley; las parejas del mismo sexo sí pueden adoptar (Ley 21.400, `ley.adopcion_parejas_mismo_sexo`).

**ESTIMACIONES (por confirmar):**
- Muestra de un banco de semen: unos $300.000 (200-350 euros por muestra en España; en Chile se traen de bancos de afuera). Por eso: Bono PAD con donante $2.050.000 por intento (PAD $1.750.000 + muestra) y 3 meses de espera; in vitro particular con donante $5.300.000.
- Inseminación con donante en una clínica: $1.200.000 por intento (700-1.700 euros en España).
- Quién de las dos lleva el embarazo lo eligen ellas; la probabilidad por intento es la de la tabla por edad de quien lo lleva.

### Congelar y donar óvulos o semen (D8-5b-3, 26-12-2026)

- Congelar óvulos: entre $2,5 y $4,5 millones (hormonas, evaluación, laboratorio y mantención inicial) y unos $35.000 al mes de mantención; Fonasa no lo cubre y las isapres hasta un 30 % según el plan (El Mostrador, 17-07-2025; Redimin). El juego cobra $3.000.000 y la cuota de $35.000 como servicio del presupuesto.
- Donar óvulos: en Chile no se pueden comprar, pero sí compensar a quien dona; las clínicas pagan "poco más de un millón" (The Clinic, 07-12-2024). El juego da $1.000.000.
- Donar semen: no hay ley que lo regule; el primer banco del país (Valparaíso, 2013) recibía donantes altruistas (The Clinic, 2013).

**ESTIMACIONES (por confirmar):**
- Compensación por donar semen: $150.000 en total (no encontré un monto chileno).
- Un in vitro con óvulos congelados resulta según la edad a la que se congelaron (la tabla in vitro); la descongelación ($1,5-2 millones según El Mostrador) va incluida en el precio del camino.
- Cada cuánto la médica habla de congelar (15 % al año a las mujeres de 31 a 38 sin hijos que la ven), cada cuánto se ve el aviso para donar con poca plata (8 % al año) y cada cuánto la mamá pregunta por los nietos (25 % al año): ritmos del juego, sin dato.

## Contratos a plazo fijo (paso 1b, `economia.contratos`)

| Dato | Fuente | Uso en el juego |
|---|---|---|
| Un contrato a plazo fijo dura como mucho un año (dos para gerentes o titulados); seguir trabajando después de que venció, o la segunda renovación, lo vuelve indefinido | Código del Trabajo, art. 159 N° 4 | `meses` llega a 12 y `renovaciones_maximas: 1`. No se usan los dos años de los titulados |
| En enero de 2026, el 24,6 % de los cotizantes del Seguro de Cesantía tenía contrato a plazo fijo (1.281.921 personas) | [Superintendencia de Pensiones, informe mensual de enero de 2026](https://www.spensiones.cl/portal/institucional/594/articles-16948_recurso_1.pdf) | Es la foto de todos los contratos vigentes; entre los contratos nuevos hay más plazo fijo, porque los indefinidos duran más |
| Más del 40 % de los asalariados privados pierde o cambia de trabajo antes de los 12 meses; Chile es de los países de la OCDE con más asalariados con menos de un año con su empleador | [OCEC UDP](https://ocec.udp.cl/cms/wp-content/uploads/2024/06/Informe-40_VF.pdf); INE citado en [Radiografía de la rotación laboral](https://sigweb.cl/wp-content/uploads/biblioteca/RadiografiaRotacionLaboral.pdf) | Respalda que los contratos cortos sean comunes, sobre todo al empezar |
| **Estimación:** 85 % de los contratos nuevos a plazo fijo antes de los 25 y 15 % después; los de los jóvenes duran 3 o 6 meses y los demás 3, 6 o 12 (6 es el más común); te renuevan con 20 % si tu desempeño es bajo (menos de 45), 40 % si es medio y 80 % si es alto; en recesión 20 % menos y en crisis 40 % menos | Ajustado con el simulador para que la desocupación de 20 a 24 quede cerca del 21,5 % (CASEN 2022) sin subir la de los adultos ni bajar los hijos por vida | `proporcion_plazo_fijo_joven`, `proporcion_plazo_fijo`, `meses`, `meses_joven`, `renovar` y `renovacion` de cada fase. Por verificar con los contratos iniciados por edad del Seguro de Cesantía |

## Pedir matrimonio y hacerlo oficial (JD2a, 27-12-2026)

- Matrimonio civil: Ley 19.947; termina con sentencia de divorcio. Entre personas del mismo sexo: Ley 21.400 (sin sociedad conyugal: separación de bienes o participación en los gananciales).
- Acuerdo de Unión Civil: Ley 20.830; separación de bienes si no pactan comunidad, y se puede terminar en el Registro Civil o ante notario.
- Dos testigos mayores de 18 años y cédulas vigentes; en la oficina y en horario de atención no se cobra (ChileAtiende, visto en resultados de búsqueda: **por confirmar** en el sitio).
- Fiesta para 100 invitados: $12.000.000 (cuantomecuesta.com, abril de 2026).

**ESTIMACIONES (por confirmar):**
- Anillo de plata $45.000 y de oro con un diamante chico $420.000; picnic $18.000; cena para dos $60.000.
- Once en la casa $90.000; fiesta de 40 invitados $2.800.000.
- La hora se da para unos dos meses después.
- Lo que pesa cada sentimiento en la respuesta (`Life.ProposalRules`) y lo que juntó el cónyuge al repartir los bienes, que se estima por su sueldo comparado con el del jugador (`Life.PropertyRegimeRules`).
