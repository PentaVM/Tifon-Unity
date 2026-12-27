# Tifón · Puerto URP para GitHub Actions

Este proyecto parcial de Unity 6.0 incluye solo Puerto. La compilación se inicia al publicar cambios del flujo en main o manualmente desde Actions.

1. Activa Unity Personal si eres elegible, según https://game.ci/docs/github/activation/ . El procedimiento requiere Unity Hub una vez. Para otra licencia hay que adaptar el flujo.
2. En Settings → Secrets and variables → Actions configura UNITY_LICENSE con el contenido del archivo .ulf, UNITY_EMAIL y UNITY_PASSWORD. Usa exclusivamente los campos protegidos de GitHub. No incluyas tokens, contraseñas ni archivos de licencia en el repositorio.
3. En Actions → Puerto URP Android → Run workflow selecciona la rama predeterminada. Comprueba los minutos disponibles antes de iniciar la compilación.
4. Si Unity termina correctamente, descarga el artefacto privado Tifon-Puerto-Android. Se conserva siete días. El APK de prueba utiliza firma de depuración y un identificador separado de Godot.

El flujo recupera por rangos el contenido de Puerto desde el ZIP original en Drive. Verifica cada SHA-256 y utiliza Godot sin interfaz únicamente como conversor. Requiere que Drive mantenga el archivo original y permita lecturas por rango. Compila en el contenedor de Android de Unity sin ejecutar el juego. El flujo no envía datos a Drive. La importación y la compilación de Unity quedan pendientes. Si Drive limita las descargas, se interrumpe la preparación.
