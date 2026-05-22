# comprobantePrueba — Extractor de Comprobantes AFIP

Herramienta de consola que extrae datos estructurados de facturas electrónicas argentinas en PDF y los devuelve como JSON. Soporta tanto PDFs digitales nativos como facturas físicas escaneadas.

---

## Requisitos

### .NET
- .NET 10 SDK

### Visual C++ Redistributable x64

`Docnet.Core`, `SkiaSharp` y `Tesseract` incluyen DLLs nativas compiladas con MSVC. En máquinas sin Visual Studio o en servidores limpios puede que no estén instaladas, lo que produce errores como `DllNotFoundException` al iniciar.

Descargá e instalá si eso ocurre:  
https://aka.ms/vs/17/release/vc_redist.x64.exe

### Paquetes NuGet (se restauran automáticamente)

Las siguientes librerías se instalan solas al hacer `dotnet restore` o `dotnet run`; no requieren instalación manual en el sistema:

| Paquete | Uso |
|---|---|
| `PdfPig` | Extracción de imágenes y texto de PDFs digitales |
| `Docnet.Core` | Rasterización de páginas PDF a imagen |
| `ZXing.Net` | Lectura de códigos QR |
| `ZXing.Net.Bindings.SkiaSharp` | Integración de ZXing con SkiaSharp para decodificar QR desde imágenes |
| `ZXing.Net.Bindings.ImageSharp` | Integración de ZXing con ImageSharp para decodificar QR desde imágenes |
| `SkiaSharp` | Procesamiento de imágenes |
| `Tesseract` | Motor OCR (binarios incluidos en el paquete) |

### Tesseract OCR — modelo de idioma (solo para escaneados sin QR legible)

El motor OCR viene incluido en el paquete NuGet. Solo hace falta bajar el modelo de español:

1. Descargá el modelo de idioma español:  
   https://github.com/tesseract-ocr/tessdata/raw/main/spa.traineddata
2. Creá la carpeta `tessdata\` en el mismo directorio que el ejecutable.
3. Copiá `spa.traineddata` dentro de esa carpeta.

Si la carpeta no existe, el programa lo informa y omite el paso OCR sin romper el flujo.

---

## Cómo ejecutar

```
dotnet run
```

El programa lista todos los PDFs en `C:\AutopackWeb\Facturas`, te pide elegir uno por número y procesa el seleccionado.

---

## Arquitectura de extracción — tres niveles en cascada

El procesamiento intenta los niveles en orden y avanza al siguiente solo si el anterior falla.

```
PDF
 │
 ├─► [Nivel 1] Imágenes embebidas nativas
 │     Usa PdfPig para extraer objetos imagen del PDF.
 │     Decodifica cada imagen con ZXing buscando QR.
 │     Funciona en: PDFs digitales donde el QR fue insertado como imagen separada.
 │     Falla en: PDFs escaneados (toda la página es una imagen sin header estándar).
 │
 ├─► [Nivel 2] Rasterización de página completa  ← principal para escaneados
 │     Usa Docnet para convertir cada página en imagen a ~252 DPI (escala 3.5x).
 │     Para cada página intenta ZXing sobre:
 │       1. Página completa
 │       2. Cuadrante inferior-derecho (ubicación estándar AFIP)
 │       3. Cuadrante inferior-izquierdo (diseños alternativos)
 │     Cada intento se hace dos veces: imagen original y versión en escala de grises.
 │     Funciona en: cualquier PDF que contenga un QR visible, incluidos escaneados.
 │
 └─► [Nivel 3] OCR con Tesseract  ← fallback cuando no hay QR
       Rasteriza las páginas igual que el Nivel 2.
       Pasa cada imagen a Tesseract (modelo spa.traineddata).
       Extrae texto y aplica Regex para buscar: CAE, CUIT, razón social, importes.
       Funciona en: facturas escaneadas sin QR o con QR ilegible.
```

Si se encuentra QR, además se intenta leer la capa de texto digital del PDF (PDFs nativos) para completar campos que el QR de AFIP no incluye (razón social, percepciones, desglose de IVA).

---

## Salida JSON

```json
{
  "archivoOriginal": "factura.pdf",
  "estadoExtraccion": "PARCIAL | OK | FALLIDO",
  "fuente": {
    "TieneQR": true,
    "TieneCapaTexto": false,
    "RequirioOCR": false,
    "Paginas": 0
  },
  "datosEmisor": {
    "Cuit": "30-12345678-9",
    "RazonSocial": null
  },
  "datosReceptor": {
    "Cuit": "20-87654321-0",
    "RazonSocial": null
  },
  "comprobante": {
    "CodTipComp": "01",
    "PuntoVenta": 1,
    "Numero": 12345678,
    "NumeroFormateado": "0001-00012345",
    "Fecha": "2024-03-15",
    "Cae": "74000000000000"
  },
  "importes": {
    "ImporteNeto": 0,
    "Total": 1210.00
  },
  "confianzaCampos": {
    "Cae": 1.0,
    "Cuit": 1.0,
    "RazonSocial": 0.0,
    "Importes": 0.0
  }
}
```

### Estados de extracción

| Estado | Descripción |
|---|---|
| `OK` | Datos completos con alta confianza |
| `PARCIAL` | Al menos CAE y CUIT encontrados; faltan otros campos |
| `FALLIDO` | No se pudo extraer ningún dato estructurado |

### Confianza de campos (`confianzaCampos`)

| Valor | Origen |
|---|---|
| `1.0` | Dato extraído del QR oficial de AFIP (máxima confianza) |
| `0.85` | Texto plano de PDF digital |
| `0.80` | OCR + Regex |
| `0.75` | OCR + Regex con patrón menos específico |

---

## Ajustes de configuración

En `Program.cs`:

| Constante | Valor por defecto | Cuándo cambiar |
|---|---|---|
| `ESCALA_RASTER` | `3.5` | Subir a `4.0` o `5.0` si los escaneados son de baja resolución |
| `TESSDATA_PATH` | `.\tessdata` | Cambiar si el modelo está en otra ruta |

---

## Limitaciones conocidas

- El QR de AFIP solo incluye importe total, no desglose de IVA ni percepciones. Esos campos requieren OCR o capa de texto.
- La razón social del emisor no está en el QR; se extrae por texto.
- OCR sobre escaneados de mala calidad (rotados, baja resolución, manchas) puede producir texto con errores que los Regex no capturen.
- Facturas con QR dañado o cubierto por un sello caen al Nivel 3.
