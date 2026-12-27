# Operación Tifón · Puerto en Unity URP

Migración parcial de la base pública 0.7.2. No se ha compilado ni ejecutado en Unity. No hay APK dentro del ZIP.

## Compilar en Windows

1. Instala y activa Unity 6.0 LTS (6000.0, preferiblemente 6000.0.62f1) en Unity Hub con Android Build Support, OpenJDK, SDK y NDK. Usa una ruta corta para el proyecto, por ejemplo C:\Tifon.
2. Extrae el ZIP. Si dispones del ZIP original sin modificar puedes ponerlo junto a Compilar.cmd. Si falta algún recurso, Preparar.ps1 lee los bloques necesarios de Drive y comprueba los SHA-256. El conversor usa Godot 4.8 portátil, descargado desde la publicación oficial y verificado. No abre la escena de juego.
3. Con Unity cerrado y PowerShell habilitado para scripts locales, inicia Compilar.cmd. Para una instalación fuera de Unity Hub usa .\Compilar.ps1 -Editor 'D:\Unity\Editor\Unity.exe' en PowerShell. Unity necesita conexión para resolver los paquetes. Si la política local de scripts impide la ejecución, consulta la política de tu equipo.
4. La compilación debe escribir Build\Tifon_Puerto_URP.apk con firma local de prueba. Ante un error de Unity revisa Unity-Android.log. No se inicia una partida. También puedes ejecutar .\Preparar.ps1, abrir esta carpeta como proyecto Unity y usar el menú Tifón → Generar Puerto o Compilar APK. No abras Raw como proyecto de juego.

Solo se genera Assets/Puerto.unity. La carpeta Raw, los conversores y la caché quedan fuera de Assets. La aplicación usa com.tifon.puerto.urp, ARM64, IL2CPP, Vulkan con alternativa OpenGL ES 3. No actualiza la instalación Godot.

## Alcance

Se recuperaron los datos de Puerto, instancias, texturas de pintura y desgaste, posiciones de focos y colisiones, 33 armas, personajes, animaciones de horda y audio. Los scripts de editor convierten geometría y materiales en recursos y generan la escena. Los objetos de Godot no se ejecutan en Android.

El código C# implementa una primera versión de Combate, Zombis y Zombis libre, movimiento y vista táctil, armas, recargas, placas, granadas, oleadas, puntos, compras y puertas. La interfaz, el cielo, el mar, la lluvia, la iluminación, las sombras, el humo y la IA son adaptaciones. El controlador usa PhysX y no reproduce exactamente Jolt. El código conserva los datos originales de accesorios, pero su personalización está pendiente.

Falta paridad en balística y penetración, destrucción, físicas de objetos, desmembramiento, ragdolls, gestos de dedos, animaciones y transiciones, obstáculos reparables, navegación vertical, reflejos de suelo, iluminación precalculada, minimapa, opciones y asistencia. No incluye las integraciones posteriores de GSR o ZeroFG. No se ha validado el rendimiento, la compatibilidad del importador, los shaders ni la ejecución en teléfono. No es una referencia equivalente para comparar FPS con la versión Godot.

En PC se usan WASD, ratón, clic izquierdo y derecho, R, Q, Espacio, C, Shift, E, G, H, T, V, F, Tab y Escape. El menú Android proporciona controles táctiles.
