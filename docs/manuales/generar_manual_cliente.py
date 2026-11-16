"""Genera el PDF reproducible del manual de cliente a partir de Markdown."""

from __future__ import annotations

import argparse
import html
import re
from pathlib import Path

from reportlab import rl_config
from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import mm
from reportlab.graphics.shapes import Drawing, Rect, Circle, Line, String, Polygon
from reportlab.platypus import (
    Image as PlatypusImage,
    ListFlowable,
    ListItem,
    Paragraph,
    PageBreak,
    KeepTogether,
    SimpleDocTemplate,
    Spacer,
    Table,
    TableStyle,
)


AZUL = colors.HexColor("#24364B")
AZUL_CLARO = colors.HexColor("#EDF8EB")
VERDE = colors.HexColor("#44AD33")
GRIS = colors.HexColor("#4B5563")
VERSION = "2.0"
LOGO = Path(__file__).resolve().parents[2] / "src/AssayLab.Infrastructure/Documentos/Assets/assaylab-logo.png"


def formato_linea(texto: str) -> str:
    salida = html.escape(texto.strip())
    salida = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", salida)
    salida = re.sub(r"`(.+?)`", r"<font name='Courier'>\1</font>", salida)
    return salida


def validar_fuente(texto: str) -> None:
    prohibidos = {
        "URL local": r"\blocalhost\b|\b127\.0\.0\.1\b",
        "dirección IP": r"\b(?:\d{1,3}\.){3}\d{1,3}\b",
        "correo": r"\b[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}\b",
        "enlace": r"https?://\S+",
        "token": r"github_pat_|ghp_|ATATT3xFfGF0|eyJ[A-Za-z0-9_-]+\.",
    }
    for nombre, patron in prohibidos.items():
        if re.search(patron, texto, re.IGNORECASE):
            raise ValueError(f"La fuente contiene un valor no permitido: {nombre}")


def estilos():
    base = getSampleStyleSheet()
    return {
        "titulo": ParagraphStyle(
            "TituloManual",
            parent=base["Title"],
            fontName="Helvetica-Bold",
            fontSize=25,
            leading=28,
            textColor=AZUL,
            alignment=TA_LEFT,
            spaceAfter=4 * mm,
        ),
        "h2": ParagraphStyle(
            "Seccion",
            parent=base["Heading2"],
            fontName="Helvetica-Bold",
            fontSize=14,
            leading=17,
            textColor=AZUL,
            spaceBefore=5 * mm,
            spaceAfter=2.5 * mm,
            keepWithNext=True,
        ),
        "cuerpo": ParagraphStyle(
            "Cuerpo",
            parent=base["BodyText"],
            fontName="Helvetica",
            fontSize=10,
            leading=14,
            textColor=colors.HexColor("#1F2937"),
            alignment=TA_LEFT,
            spaceAfter=2.5 * mm,
        ),
        "aviso": ParagraphStyle(
            "Aviso",
            parent=base["BodyText"],
            fontName="Helvetica-Bold",
            fontSize=9.5,
            leading=14,
            textColor=AZUL,
            backColor=AZUL_CLARO,
            borderColor=VERDE,
            borderWidth=0.7,
            borderPadding=7,
            spaceAfter=5 * mm,
        ),
        "lista": ParagraphStyle(
            "Lista",
            parent=base["BodyText"],
            fontName="Helvetica",
            fontSize=9.2,
            leading=13,
            textColor=colors.HexColor("#1F2937"),
        ),
        "tabla": ParagraphStyle(
            "Tabla",
            parent=base["BodyText"],
            fontName="Helvetica",
            fontSize=8.8,
            leading=12,
            textColor=colors.HexColor("#1F2937"),
        ),
        "tabla_encabezado": ParagraphStyle(
            "TablaEncabezado",
            parent=base["BodyText"],
            fontName="Helvetica-Bold",
            fontSize=8.8,
            leading=12,
            textColor=AZUL,
        ),
        "pie_imagen": ParagraphStyle(
            "PieImagen",
            parent=base["BodyText"],
            fontName="Helvetica-Oblique",
            fontSize=8,
            leading=10,
            textColor=GRIS,
            alignment=TA_CENTER,
            spaceBefore=1.5 * mm,
            spaceAfter=4 * mm,
        ),
    }


def pie_pagina(canvas, documento):
    canvas.saveState()
    ancho, _ = A4
    if LOGO.is_file():
        canvas.drawImage(str(LOGO), 18 * mm, 277 * mm, width=36 * mm, height=13 * mm, preserveAspectRatio=True, mask="auto")
    canvas.setFont("Helvetica-Bold", 8)
    canvas.setFillColor(AZUL)
    canvas.drawRightString(ancho - 18 * mm, 283 * mm, "GUÍA DEL PORTAL CLIENTE")
    canvas.setStrokeColor(VERDE)
    canvas.line(18 * mm, 274 * mm, ancho - 18 * mm, 274 * mm)
    canvas.setStrokeColor(colors.HexColor("#CBD5E1"))
    canvas.line(18 * mm, 14 * mm, ancho - 18 * mm, 14 * mm)
    canvas.setFont("Helvetica-Bold", 7.5)
    canvas.setFillColor(VERDE)
    canvas.drawString(18 * mm, 9 * mm, "MANUAL DE USO DEL PORTAL CLIENTE")
    canvas.setFont("Helvetica", 7.5)
    canvas.setFillColor(GRIS)
    canvas.drawRightString(ancho - 18 * mm, 9 * mm, f"Guía {VERSION} · 13 nov 2026 · Página {documento.page} / {documento.paginas_esperadas}")
    canvas.restoreState()


def convertir_tabla(filas: list[str], ancho_util: float, estilo_tabla, estilo_encabezado):
    datos = []
    for numero, fila in enumerate(filas):
        celdas = [celda.strip() for celda in fila.strip().strip("|").split("|")]
        if numero == 1 and all(re.fullmatch(r":?-{3,}:?", celda) for celda in celdas):
            continue
        estilo = estilo_encabezado if numero == 0 else estilo_tabla
        datos.append([Paragraph(formato_linea(celda), estilo) for celda in celdas])

    columnas = len(datos[0])
    if columnas == 2:
        anchos = [ancho_util * 0.31, ancho_util * 0.69]
        if datos[0][0].getPlainText() == "Página":
            anchos = [ancho_util * 0.12, ancho_util * 0.88]
    elif columnas == 3:
        anchos = [ancho_util * 0.20, ancho_util * 0.30, ancho_util * 0.50]
    else:
        anchos = [ancho_util / columnas] * columnas

    tabla = Table(datos, colWidths=anchos, repeatRows=1, hAlign="LEFT")
    tabla.setStyle(
        TableStyle(
            [
                ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#CFECC8")),
                ("TEXTCOLOR", (0, 0), (-1, 0), AZUL),
                ("FONTNAME", (0, 0), (-1, 0), "Helvetica-Bold"),
                ("VALIGN", (0, 0), (-1, -1), "TOP"),
                ("GRID", (0, 0), (-1, -1), 0.35, colors.HexColor("#AAB7C4")),
                ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, AZUL_CLARO]),
                ("LEFTPADDING", (0, 0), (-1, -1), 5),
                ("RIGHTPADDING", (0, 0), (-1, -1), 5),
                ("TOPPADDING", (0, 0), (-1, -1), 5),
                ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
            ]
        )
    )
    return tabla


def esquema(nombre: str, ancho: float):
    """Ilustraciones vectoriales orientativas, no capturas de una sesión real."""
    alturas = {"recorrido": 82, "correos": 120, "portal": 200, "revision": 92,
               "pago": 64, "avance": 126, "documentos": 112, "verificar": 92}
    alto = alturas[nombre]
    d = Drawing(ancho, alto)
    borde = colors.HexColor("#D5E6D1")
    def caja(x, y, w, h, fill=AZUL_CLARO):
        d.add(Rect(x, y, w, h, rx=8, ry=8, fillColor=fill, strokeColor=borde, strokeWidth=.7))
    def texto(x, y, valor, tam=9, bold=False, color=AZUL):
        d.add(String(x, y, valor, fontName="Helvetica-Bold" if bold else "Helvetica", fontSize=tam, fillColor=color))
    def boton(x, y, w, etiqueta):
        caja(x, y, w, 24, VERDE); texto(x+8, y+8, etiqueta, 8, True, colors.HexColor("#12370B"))
    def flecha(x, y, w):
        d.add(Line(x, y, x+w-4, y, strokeColor=VERDE, strokeWidth=1.8))
        d.add(Polygon([x+w-7,y+3,x+w,y,x+w-7,y-3], fillColor=VERDE, strokeColor=VERDE))
    def fila_etapas(y, w, etiquetas):
        paso = w / len(etiquetas)
        for i, etiqueta in enumerate(etiquetas):
            x = i * paso
            caja(x, y, paso-8, 48)
            texto(x+8, y+29, str(i+1).zfill(2), 8, True, colors.HexColor("#247422"))
            texto(x+8, y+12, etiqueta, 9, True)
    if nombre == "recorrido":
        fila_etapas(24, ancho, ["Solicitud", "Cotización", "Pago", "Análisis", "Informe"])
        texto(0, 7, "Un mismo proceso. Cinco etapas. Siempre sabrás quién debe actuar.", 9)
    elif nombre == "correos":
        w = (ancho-14)/2
        for i, (titulo, sub, etiqueta) in enumerate([
            ("1. ACTIVA TU ACCESO", "Solo si todavía no tienes cuenta", "Activar mi cuenta"),
            ("2. REVISA TU SOLICITUD", "Abre la orden que te envió el laboratorio", "Revisar solicitud")]):
            x = i*(w+14); caja(x, 8, w, 104, colors.white)
            texto(x+12, 90, titulo, 9, True)
            texto(x+12, 70, sub, 8)
            boton(x+12, 28, w-24, etiqueta)
    elif nombre == "portal":
        caja(0, 2, ancho, 194, colors.white)
        texto(12, 176, "Mis procesos", 16, True)
        texto(ancho-164, 178, "Mis informes  |  Cerrar sesión", 8)
        etiquetas=[("3", "Procesos registrados"), ("1", "Requieren tu revisión"), ("1", "Informes finales listos")]
        for i,(n,label) in enumerate(etiquetas):
            w=(ancho-40)/3; x=12+i*(w+8); caja(x, 128, w, 35)
            texto(x+8, 141, n, 14, True); texto(x+25, 141, label, 7.2)
        texto(13, 109, "ORDEN-DEMO  ·  Muestra de ejemplo", 9, True)
        texto(ancho-112, 109, "En ejecución", 8, True, colors.HexColor("#247422"))
        texto(13, 89, "Solicitud   /   Cotización   /   Pago   /   Análisis   /   Informe", 8)
        d.add(Rect(13, 66, ancho-26, 8, rx=4, ry=4, fillColor=AZUL_CLARO, strokeColor=None))
        d.add(Rect(13, 66, (ancho-26)*.67, 8, rx=4, ry=4, fillColor=VERDE, strokeColor=None))
        texto(13, 50, "8 de 12 análisis completados · 67 %", 8, True)
        texto(13, 21, "Siguiente paso: Laboratorio", 8)
        boton(ancho-124, 12, 110, "Ver mi proceso")
    elif nombre == "revision":
        pasos=[("Revisa los datos", "Muestra, cliente y análisis"), ("Responde", "Aprueba o explica el cambio"), ("El laboratorio continúa", "Cotiza o prepara otra revisión")]
        w=(ancho-28)/3
        for i,(titulo,sub) in enumerate(pasos):
            x=i*(w+14); caja(x, 22, w, 62); texto(x+8, 61, titulo, 8.7, True)
            texto(x+8, 42, sub, 7.1)
            if i<2: flecha(x+w+2, 55, 10)
        texto(0, 7, "Si pides cambios, recibirás una revisión nueva de la misma solicitud.", 8)
    elif nombre == "pago":
        fila_etapas(6, ancho, ["Cotización aprobada", "Pago por confirmar", "Orden para análisis"])
    elif nombre == "avance":
        caja(0, 8, ancho, 110, colors.white)
        texto(14, 94, "En ejecución", 13, True); texto(ancho-146, 94, "67 % de los análisis", 10, True)
        d.add(Rect(14, 70, ancho-28, 10, rx=5, ry=5, fillColor=AZUL_CLARO, strokeColor=None))
        d.add(Rect(14, 70, (ancho-28)*.67, 10, rx=5, ry=5, fillColor=VERDE, strokeColor=None))
        texto(14, 49, "8 de 12 completados · 2 en ejecución · 4 por completar", 9)
        texto(14, 27, "El informe todavía debe revisarse y emitirse.", 9, True)
    elif nombre == "documentos":
        w=(ancho-14)/2
        for i,(titulo,sub,etiqueta) in enumerate([
            ("VISTA PREVIA", "Borrador compartido para revisión", "Descargar vista previa"),
            ("INFORME FINAL", "Documento emitido con QR", "Descargar informe final")]):
            x=i*(w+14); caja(x, 8, w, 96, colors.white)
            texto(x+12, 83, titulo, 11, True); texto(x+12, 63, sub, 8)
            boton(x+12, 23, w-24, etiqueta)
    elif nombre == "verificar":
        fila_etapas(30, ancho, ["Escanea el QR", "Revisa el registro", "Compara tu PDF"])
        texto(0, 9, "La comparación del archivo se hace en tu navegador, sin subir el PDF.", 9)
    return KeepTogether([d, Paragraph("Esquema orientativo. Datos ficticios; no es una captura de pantalla.", estilos()["pie_imagen"])])


def construir_elementos(texto: str, ancho_util: float, directorio_fuente: Path):
    e = estilos()
    lineas = texto.splitlines()
    elementos = []
    indice = 0

    while indice < len(lineas):
        linea = lineas[indice].strip()
        if not linea:
            indice += 1
            continue
        if linea == "<!-- pagina -->":
            elementos.append(PageBreak()); indice += 1; continue
        marca = re.fullmatch(r"<!-- esquema:(\w+) -->", linea)
        if marca:
            elementos.append(esquema(marca.group(1), ancho_util)); indice += 1; continue
        if linea.startswith("# "):
            elementos.append(Paragraph(formato_linea(linea[2:]), e["titulo"]))
            indice += 1
            continue
        if linea.startswith("## "):
            elementos.append(Paragraph(formato_linea(linea[3:]), e["h2"]))
            indice += 1
            continue
        if linea.startswith("> "):
            elementos.append(Paragraph(formato_linea(linea[2:]), e["aviso"]))
            indice += 1
            continue
        coincidencia_imagen = re.fullmatch(r"!\[(.+?)\]\((.+?)\)", linea)
        if coincidencia_imagen:
            descripcion, ruta_relativa = coincidencia_imagen.groups()
            ruta = (directorio_fuente / ruta_relativa).resolve()
            raiz_documental = directorio_fuente.parent.resolve()
            if raiz_documental not in ruta.parents or ruta.suffix.lower() not in {".png", ".jpg", ".jpeg"}:
                raise ValueError("La imagen del manual debe estar dentro de docs y usar PNG o JPEG.")
            if not ruta.is_file():
                raise FileNotFoundError(f"No existe la imagen del manual: {ruta_relativa}")
            imagen = PlatypusImage(str(ruta))
            factor = min(ancho_util / imagen.imageWidth, (108 * mm) / imagen.imageHeight, 1)
            imagen.drawWidth = imagen.imageWidth * factor
            imagen.drawHeight = imagen.imageHeight * factor
            imagen.hAlign = "CENTER"
            elementos.append(imagen)
            elementos.append(Paragraph(formato_linea(descripcion), e["pie_imagen"]))
            indice += 1
            continue
        if linea.startswith("|"):
            filas = []
            while indice < len(lineas) and lineas[indice].strip().startswith("|"):
                filas.append(lineas[indice].strip())
                indice += 1
            elementos.append(convertir_tabla(filas, ancho_util, e["tabla"], e["tabla_encabezado"]))
            elementos.append(Spacer(1, 3 * mm))
            continue
        if re.match(r"^- ", linea):
            items = []
            while indice < len(lineas) and re.match(r"^- ", lineas[indice].strip()):
                items.append(ListItem(Paragraph(formato_linea(lineas[indice].strip()[2:]), e["lista"])))
                indice += 1
            elementos.append(
                ListFlowable(
                    items,
                    bulletType="bullet",
                    bulletChar="•",
                    bulletFontName="Helvetica",
                    leftIndent=5 * mm,
                    bulletColor=AZUL,
                )
            )
            elementos.append(Spacer(1, 2 * mm))
            continue
        if re.match(r"^\d+\. ", linea):
            items = []
            while indice < len(lineas) and re.match(r"^\d+\. ", lineas[indice].strip()):
                contenido = re.sub(r"^\d+\. ", "", lineas[indice].strip())
                items.append(ListItem(Paragraph(formato_linea(contenido), e["lista"])))
                indice += 1
            elementos.append(ListFlowable(items, bulletType="1", leftIndent=7 * mm, bulletColor=AZUL))
            elementos.append(Spacer(1, 2 * mm))
            continue

        parrafo = [linea]
        indice += 1
        while indice < len(lineas):
            siguiente = lineas[indice].strip()
            if not siguiente or siguiente.startswith(("#", ">", "|", "- ", "<!--")) or re.match(r"^\d+\. ", siguiente):
                break
            parrafo.append(siguiente)
            indice += 1
        elementos.append(Paragraph(formato_linea(" ".join(parrafo).replace("  ", " · ")), e["cuerpo"]))

    return elementos


def generar(origen: Path, destino: Path) -> None:
    texto = origen.read_text(encoding="utf-8")
    validar_fuente(texto)
    destino.parent.mkdir(parents=True, exist_ok=True)
    rl_config.invariant = True
    documento = SimpleDocTemplate(
        str(destino),
        pagesize=A4,
        rightMargin=18 * mm,
        leftMargin=18 * mm,
        topMargin=29 * mm,
        bottomMargin=20 * mm,
        title=f"Guía del portal cliente AssayLab {VERSION}",
        author="Equipo AssayLab",
        subject="Acceso, solicitud, cotización, pago, análisis, informe y autenticidad",
        creator="AssayLab",
    )
    elementos = construir_elementos(texto, documento.width, origen.parent)
    documento.paginas_esperadas = texto.count("<!-- pagina -->") + 1
    documento.build(elementos, onFirstPage=pie_pagina, onLaterPages=pie_pagina)
    if documento.page != documento.paginas_esperadas:
        raise ValueError("El contenido desbordó las páginas previstas; revisa la maquetación antes de entregar.")


def main() -> int:
    parser = argparse.ArgumentParser(description="Genera el manual de cliente en PDF.")
    parser.add_argument("--origen", type=Path, default=Path(__file__).with_name("manual-cliente-v2.md"))
    parser.add_argument("--salida", type=Path, default=Path(__file__).with_name("manual-cliente-v2.pdf"))
    args = parser.parse_args()
    generar(args.origen, args.salida)
    print(args.salida)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
