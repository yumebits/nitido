# Seguridad / Security

**¿Encontraste una vulnerabilidad?** No abras un issue público. Usa **Security > Report a vulnerability** en esta página.
***Found a vulnerability?** Don't open a public issue. Use **Security > Report a vulnerability** on this page.*

## Qué protege Nítido / What Nitido does
- **Herramientas por ruta completa.** `dism`, `sfc`, `sc` y las demás se abren desde la carpeta de Windows, para que un archivo falso junto a Nitido.exe no corra como administrador.
- **Historial validado.** El historial vive en la carpeta del usuario, donde otros programas pueden escribir. Al deshacer, solo se aceptan claves, servicios y tareas que Nítido conoce. Lo que afecta al arranque de todo el equipo lleva además un sello guardado en HKLM.
- **Navegador sin permisos de administrador.** Las páginas del proyecto se abren a través del Explorador.
- **Sin descargas propias.** Nítido no baja ni ejecuta código de internet. Los programas los instala winget, que comprueba cada archivo.
- **Reportes a la vista.** Se quitan usuario, nombre del equipo, correos, IP y MAC, y nada se envía solo.

## Límites conocidos / Known limits
- Es un programa portátil: si otro programa malicioso ya corre en tu PC, podría reemplazar Nitido.exe. Descárgalo solo desde la página de versiones.
- Los archivos todavía no están firmados.
