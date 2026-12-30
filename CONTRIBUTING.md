# Cómo ayudar / How to help

## Traducir / Translate
1. Copia `idiomas/en.txt` con el código de tu idioma: `pt.txt`, `fr.txt`, `de.txt`… Si tu idioma ya está, corrige ese archivo; `zh.txt`, `ja.txt` y `ko.txt` se tradujeron con IA y necesitan revisión.
2. Traduce solo las líneas que empiezan con `>`. Conserva los espacios del principio y del final, `\n`, `{0}` y `{1}`.
3. Corre `python herramientas/revisar_idiomas.py`.

*Chinese, Japanese and Korean were translated with AI: corrections to those files are very welcome. For a new language, copy `idiomas/en.txt` with your language code, translate only the lines starting with `>`, keep leading/trailing spaces, `\n`, `{0}` and `{1}`, then run the script.*

## Agregar un ajuste / Add a tweak
Un ajuste entra si:
- hay una fuente que diga qué hace (de preferencia, Microsoft Learn);
- se puede deshacer por completo;
- explica en palabras simples qué pasa por dentro y qué se nota, incluso si es "casi nada";
- no apaga Defender, el firewall ni Windows Update.

Va en `src/Catalog.cs` y su explicación en `src/Explica.cs`. El texto se escribe en español neutro y se traduce en `idiomas/`.

*A tweak is accepted if it has a source, can be fully undone, is explained in plain words, and doesn't disable Defender, the firewall or Windows Update.*

## Código / Code
Debe compilar con `Compilar.cmd`, es decir, con C# 5 y sin paquetes externos. Las pruebas cambian el registro: córrelas solo en una máquina virtual.

*It must build with `Compilar.cmd` (C# 5, no external packages). Tests change the registry: run them only in a virtual machine.*
