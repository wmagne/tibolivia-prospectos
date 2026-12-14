# Servicios del sitio web y sus campañas

La búsqueda diaria revisa el sitio (repositorio `wmagne/TIBoliviaWeb`, carpeta `sitio/`, y el guion del asistente
`contacto/ficha_ventas.md`). Si aparece un producto o servicio que no está en esta tabla, se le arma su campaña
en `src/TiBolivia.Prospeccion/Data/PaqueteCampanasWeb.cs` (correo con enlace a su página, WhatsApp como tarea,
seguimiento y llamada) y su regla en `appsettings.json` (`Campanas:OtrasAutoInscripciones`, antes de las reglas
generales), se agrega la fila aquí y se avisa en el informe del día.

Revisado por última vez: 2026-12-14 (commit 88b5321 del sitio: sin productos ni precios nuevos. Lo nuevo es la sección «Tutoriales» con videos de 1 minuto por negocio (farmacia, tienda, ferretería y restaurante) y que el sitio sacó las licorerías de todo lo público el 13/12, por la regla de Waldo de no nombrar el alcohol. Las campañas del Sistema y de delivery dejaron de nombrar licorerías y «six pack», y esas palabras quedan prohibidas en las campañas del Sistema. Los precios internos no se escriben aquí: este repositorio es público.)

| Producto en el sitio | Página | Campaña en el sistema | A quién se inscribe (regla) |
| --- | --- | --- | --- |
| Sistema TIBolivia (07/12; GRATIS desde el 09/12, con cobro QR gratis y venta sin internet; sin precios en lo público) | /sistema/ (registro en sistema.tibolivia.com/registro) | Sistema TIBolivia: prueba gratis (<rubro>) por correo y WhatsApp Sistema: <segmento> (celular) | Por palabras del rubro: farmacias, tiendas, ferreterías, restaurantes, gimnasios, inmobiliarias, condominios y estaciones (correo); tiendas, restaurantes y panaderías, gimnasios, condominios, estaciones, seguridad y limpieza (celular, 8/día cada una) |
| Condominios y estaciones de servicio en el Sistema (nuevo, 08/12) | /sistema/#nuevos-rubros | Sistema TIBolivia: prueba gratis (Condominios) y (Estaciones de servicio) | Nombre, necesidad o notas con condominio o estación de servicio, con correo (20/día) y recontacto (20/día) |
| Facturación en línea SIAT (desde Bs 79) | /facturacion/ | Facturación SIAT desde Bs 79 (sitio web) | Comercios, ferreterías, librerías, distribuidoras e importadoras (80/día) |
| Cobros con QR confirmados por el banco | /cobros-qr/ | Cobros con QR confirmados por el banco (sitio web) | Gastronomía (100/día) y comercio minorista (40/día) |
| Sistema de ventas e inventario | / (#productos) | Publicidad por rubro (correo) y la de Novedades | Resto de empresas con correo |
| Apps de pedidos y delivery | / (#productos) | Apps de pedidos y delivery (sitio web) | Negocios con delivery, licorerías, courier y mensajería (60/día) |
| Asistente con IA para su web (nuevo) | / (el chat del sitio) | Asistente con IA para su web (sitio web) | Empresas con correo y sitio web propio (40/día) |
| Área de sistemas y correo | / (#productos) | Correo corporativo (empresas que usan Gmail o Hotmail) | Manual |
| Sistema para flotas de transporte interdepartamental (nuevo) | /transporte/ | Transporte interdepartamental: pasajes y encomiendas (sitio web) | Nombre o notas con interdepartamental, terminal de buses, transporte de pasajeros, bus cama, flota (30/día nuevos + recontacto de contactados hace 21 días) |
| Sistema de ventas para farmacias (lotes y vencimientos) | /farmacias/ | Farmacias: lotes y vencimientos (sitio web) | Farmacias, boticas y droguerías con correo (regla apagada desde el 05/12: la reemplaza Sistema TIBolivia) |
| Sistema de ventas para ferreterías (unidades de medida y crédito) | /ferreterias/ | Ferreterías: unidades de medida y crédito (sitio web) | Ferreterías, barracas y materiales de construcción con correo (regla apagada desde el 05/12: la reemplaza Sistema TIBolivia) |
| Sistema de ventas para carnicerías (venta por kilo) | /carnicerias/ | Carnicerías: venta por kilo y compras (sitio web) | Carnicerías, embutidos y frigoríficos con correo (regla apagada desde el 05/12: la reemplaza Sistema TIBolivia, rubro Tiendas) |
| TIB RadioMóvil (app de taxis, próximamente) | /radiomovil/ | Sin campaña: solo lista de espera, sin fechas ni condiciones | — |
| Todo junto («Venda, cobre y facture») | / | Novedades TIBolivia: venda, cobre y facture (recontacto) | Contactados hace más de 21 días que no respondieron (150/día) |
