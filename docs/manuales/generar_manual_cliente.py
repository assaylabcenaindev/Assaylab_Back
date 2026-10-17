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
from reportlab.platypus import (
    Image as PlatypusImage,
    ListFlowable,
    ListItem,
    Paragraph,
    SimpleDocTemplate,
    Spacer,
    Table,
    TableStyle,
)


AZUL = colors.HexColor("#17365D")
AZUL_CLARO = colors.HexColor("#EAF1F8")
ROJO = colors.HexColor("#A61B1B")
GRIS = colors.HexColor("#4B5563")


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
            fontSize=23,
            leading=28,
            textColor=AZUL,
            alignment=TA_CENTER,
            spaceAfter=10 * mm,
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
            fontSize=9.5,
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
            textColor=ROJO,
            backColor=colors.HexColor("#FDECEC"),
            borderColor=colors.HexColor("#E7A8A8"),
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
            fontSize=8,
            leading=10.5,
            textColor=colors.HexColor("#1F2937"),
        ),
        "tabla_encabezado": ParagraphStyle(
            "TablaEncabezado",
            parent=base["BodyText"],
            fontName="Helvetica-Bold",
            fontSize=8,
            leading=10.5,
            textColor=colors.white,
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
    canvas.setStrokeColor(colors.HexColor("#CBD5E1"))
    canvas.line(18 * mm, 14 * mm, ancho - 18 * mm, 14 * mm)
    canvas.setFont("Helvetica-Bold", 7.5)
    canvas.setFillColor(ROJO)
    canvas.drawString(18 * mm, 9 * mm, "PROTOTIPO — NO VÁLIDO PARA ENTREGA FINAL")
    canvas.setFont("Helvetica", 7.5)
    canvas.setFillColor(GRIS)
    canvas.drawRightString(ancho - 18 * mm, 9 * mm, f"AssayLab · Manual v1.1-prototipo · Página {documento.page}")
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
        anchos = [ancho_util * 0.32, ancho_util * 0.68]
    elif columnas == 3:
        anchos = [ancho_util * 0.20, ancho_util * 0.30, ancho_util * 0.50]
    else:
        anchos = [ancho_util / columnas] * columnas

    tabla = Table(datos, colWidths=anchos, repeatRows=1, hAlign="LEFT")
    tabla.setStyle(
        TableStyle(
            [
                ("BACKGROUND", (0, 0), (-1, 0), AZUL),
                ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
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
            if not siguiente or siguiente.startswith(("#", ">", "|", "- ")) or re.match(r"^\d+\. ", siguiente):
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
        topMargin=18 * mm,
        bottomMargin=20 * mm,
        title="Manual guía del cliente AssayLab v1.1-prototipo",
        author="Equipo AssayLab",
        subject="Guía provisional de acceso y cotizaciones",
        creator="AssayLab",
    )
    elementos = construir_elementos(texto, documento.width, origen.parent)
    documento.build(elementos, onFirstPage=pie_pagina, onLaterPages=pie_pagina)


def main() -> int:
    parser = argparse.ArgumentParser(description="Genera el manual de cliente en PDF.")
    parser.add_argument("--origen", type=Path, default=Path(__file__).with_name("manual-cliente-v1.md"))
    parser.add_argument("--salida", type=Path, default=Path(__file__).with_name("manual-cliente-v1-prototipo.pdf"))
    args = parser.parse_args()
    generar(args.origen, args.salida)
    print(args.salida)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
