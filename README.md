<p align="center">
  <img src="src/Mark.png" width="82" alt="">
</p>
<h1 align="center">Linde</h1>
<p align="center">
  <strong>Inglés ⇄ español sin cambiar de ventana</strong><br>
  Pulsa <kbd>Alt</kbd> + <kbd>T</kbd>, escribe lo que leíste o creíste oír y vuelve a la serie.
</p>
<p align="center">
  <a href="https://github.com/sCarlosDev/Linde/releases/download/v1.0.0/Linde-v1.0.0-win-x64.zip"><strong>Descargar para Windows x64</strong></a>
  · <a href="#instalación">Instalación</a>
  · <a href="#atajos">Atajos</a>
  · <a href="#privacidad">Privacidad</a>
</p>

¿Has oído algo parecido a *as the matter of fact* y el subtítulo decía *la verdad*? Escribe `*As the matter of fact (La verdad)` y pulsa **Tab**. Linde intentará reconstruir la frase, explicar la corrección y darte un ejemplo para la próxima vez.

<p align="center">
  <img src="docs/de-oido.png" width="616" alt="Linde propone As a matter of fact y explica cómo se pronuncia y cuándo se usa.">
</p>

| Qué necesitas | Prueba a escribir | Pulsa |
| --- | --- | --- |
| Entender una expresión | `I’ll take a rain check.` | **Enter** |
| Decir algo de forma natural | `Al final me he animado a ir.` | **Tab** |
| Reconstruir lo que oíste | `*ai dunno (no lo sé)` | **Tab** |

El asterisco activa el **modo de oído escrito**. La pista entre paréntesis es opcional. El punto rojo indica que el modo está activo. Linde no graba el micrófono ni el audio del PC. La interpretación es una hipótesis y puede diferir del diálogo original.

## Instalación

La versión 1.0.0 está preparada para **Windows x64**, con conexión a internet y una **cuenta propia de ChatGPT Plus** con acceso al modelo `gpt-6-luna` en Codex. Linde utiliza la cuota de esa cuenta. La aplicación no incluye una suscripción ni solicita una clave de API.

### 1. Prepara Windows

- Instala [**.NET Desktop Runtime 10** para Windows x64](https://dotnet.microsoft.com/es-es/download/dotnet/10.0). Elige la descarga de **escritorio** que incluye WPF.
- Para instalar Codex mediante npm, instala [Node.js LTS](https://nodejs.org/es/download) y abre una ventana nueva de PowerShell. Si ya tienes Codex CLI instalado y conectado, pasa al paso 3.

### 2. Inicia sesión en Codex

Ejecuta estos comandos en PowerShell, uno por uno.

```powershell
npm.cmd install -g @openai/codex
codex.cmd login
codex.cmd login status
```

Elige **Iniciar sesión con ChatGPT** y completa el acceso en el navegador. El último comando te permite comprobar la sesión. Consulta la [guía oficial de Codex CLI](https://developers.openai.com/codex/cli/) y la [guía de autenticación](https://developers.openai.com/codex/auth/) si necesitas ayuda.

### 3. Abre Linde

1. [Descarga el ZIP de Linde 1.0.0](https://github.com/sCarlosDev/Linde/releases/download/v1.0.0/Linde-v1.0.0-win-x64.zip). En la [página de la versión](https://github.com/sCarlosDev/Linde/releases/tag/v1.0.0) también encontrarás su suma SHA-256.
2. Pulsa **Extraer todo** y elige una carpeta donde quieras conservar la aplicación. Mantén juntos los cuatro archivos.
3. Ejecuta `Linde.exe` y pulsa **Conectar con Codex**. El botón autoriza a Linde a usar la sesión local que configuraste antes.
4. Escribe `I'm in.` y pulsa **Enter**. Según el contexto, una posible traducción es *Me apunto*. Pulsa **Esc** para volver a tu ventana y **Alt + T** para abrir Linde de nuevo.

> El ejecutable se distribuye sin firma digital. Puedes verificar la descarga en PowerShell con `Get-FileHash .\Linde-v1.0.0-win-x64.zip -Algorithm SHA256` desde la carpeta de descargas o compilar el proyecto localmente.

## Atajos

| Tecla | Acción |
| --- | --- |
| **Alt + T** | Muestra Linde sobre la ventana activa y lleva el cursor al campo de texto. |
| **Enter** | Pide una traducción rápida. |
| **Tab** | Pide una explicación con ejemplos. Si ya está cargada, la contrae o la vuelve a mostrar. |
| **Ctrl + I** | Alterna entre detección automática, inglés → español y español → inglés. El modo de oído parte siempre del inglés. |
| **Ctrl + Mayús + C** | Copia la traducción. |
| **F2** / **F3** | Reproduce la frase inglesa con la voz estadounidense o británica disponible en Windows. |
| **Esc** | Cancela la consulta en curso, limpia el panel y vuelve a la ventana anterior. |

### Iniciar en segundo plano con Windows

Es opcional. Pulsa **Win + R**, escribe `shell:startup` y pulsa **Enter**. Crea en esa carpeta un **acceso directo** a `Linde.exe`. En sus propiedades, añade un espacio y `--background` al final de **Destino**, después de las comillas que rodean la ruta. Al iniciar sesión podrás usar **Alt + T** directamente.

Para cerrar el proceso, abre **··· → Salir de Linde**. Para desinstalarlo, quita el acceso directo si lo creaste y elimina la carpeta extraída. Si quieres retirar antes el permiso local, usa **··· → Desconectar Linde**.

## Privacidad

- **Tú decides cuándo enviar texto.** Al abrir Linde o escribir no se pide una traducción. Al solicitarla con Enter, Tab o sus botones, se envían el texto, la pista y las instrucciones de traducción a OpenAI a través de Codex.
- **Cada instalación utiliza su propia sesión.** El cliente oficial de Codex gestiona la autenticación. Linde comprueba que la sesión corresponde a ChatGPT Plus y no utiliza claves de API como alternativa.
- **Linde no mantiene un historial de traducciones.** Solicita hilos efímeros y desactiva la persistencia del historial en el proceso de Codex. El tratamiento de datos del servicio y los registros internos del cliente dependen de OpenAI y de tu configuración.
- En `%LOCALAPPDATA%\Linde` se guarda el permiso mediante un archivo vacío y se crea un directorio de trabajo para Codex. Desconectar Linde revoca ese permiso sin cerrar tu sesión de Codex en otras aplicaciones.
- Si comunicas un problema, usa una frase inventada. Evita compartir datos de cuenta, capturas de tu perfil, archivos de autenticación o registros completos.

## Si algo falla

| Síntoma | Qué comprobar |
| --- | --- |
| Windows pide instalar .NET | Comprueba que instalaste **Desktop Runtime 10 x64**. |
| Alt + T no abre el panel | Vuelve a ejecutar `Linde.exe`. Si aparece un aviso de conflicto, libera el atajo en la otra aplicación y reinicia Linde. |
| Linde no encuentra Codex | Reinicia Linde después de instalar Codex. Para instalaciones personalizadas, define la variable de usuario `LINDE_CODEX_EXE` con la ruta absoluta al `codex.exe` oficial. Debe apuntar al ejecutable nativo. |
| Hay un aviso de sesión o límite | Comprueba `codex.cmd login status`, el plan Plus, la disponibilidad del modelo y la cuota de tu cuenta. La primera consulta puede tardar un poco más mientras arranca Codex. |
| Falta un botón de pronunciación | Instala una voz inglesa de EE. UU. o del Reino Unido compatible con SAPI y reinicia Linde. |

## Desarrollo

El proyecto usa C# y WPF. Para compilar necesitas Windows x64 y el [SDK de .NET 10](https://dotnet.microsoft.com/es-es/download/dotnet/10.0). Desde la raíz del repositorio ejecuta lo siguiente.

```powershell
dotnet run --project tests/Linde.Tests.csproj -c Release
dotnet publish src/Linde.csproj -c Release -o .\dist
```

Las pruebas locales cubren el análisis de frases, el modo de oído, la carga del panel y el permiso de conexión. Se ejecutan sin iniciar sesión ni enviar consultas. La aplicación queda en `dist\Linde.exe`.

- [Panel.xaml](src/Panel.xaml) y [Panel.xaml.cs](src/Panel.xaml.cs) definen la interfaz y la interacción.
- [Motor.cs](src/Motor.cs) interpreta la consulta y se comunica con Codex por entrada y salida estándar.
- [Program.cs](src/Program.cs) gestiona el atajo global, la instancia única y la posición de la ventana.

Linde es un proyecto independiente, sin afiliación con OpenAI.
