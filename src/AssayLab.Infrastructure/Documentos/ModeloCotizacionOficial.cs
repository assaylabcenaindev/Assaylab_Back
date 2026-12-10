using System.Text.Json;

namespace AssayLab.Infrastructure.Documentos;

/// <summary>Textos de la fuente aportada el 06/12/2026. Los datos bancarios y las
/// imágenes se completan en la configuración privada, no en código fuente.</summary>
public static class ModeloCotizacionOficial
{
    public static ConfiguracionPlantillaCotizacion Crear() => new(
        Organizacion: "LABORATORIO CENAIN — ASSAYLAB CÍA. LTDA.",
        Titulo: "OFERTA DE SERVICIOS",
        Aviso: "",
        ColorPrimario: "#00865b",
        PiePagina: "Av. Real Audiencia N66-97 y De los Eucaliptos, piso 3 · Telfs.: 2483333 / 3500276 / 3465302 · Cel.: 0997101449 · e-mail: assaylabcenain@gmail.com · Página web: www.assaylabcenain.com.ec · Quito - Ecuador",
        TerminosCondiciones: """
        • Si el cliente requiere que en el informe de resultados se haga una declaración de conformidad del resultado obtenido con una especificación o norma, deberá solicitarla al laboratorio por escrito y deberá definirse claramente la norma o especificación a utilizarse.

        • El laboratorio guardará absoluta reserva y confidencialidad sobre toda la información que conozca del solicitante, excepto si esta información es requerida por la ley o por acuerdos contractuales, en cuyo caso se dará a conocer al cliente la información solicitada y proporcionada. Los contratantes, en caso de controversia, agotarán todas las instancias para una solución de mutuo acuerdo; caso contrario se someterán a un centro de mediación o a los jueces competentes de la ciudad de Quito, por lo que renuncian a fuero y domicilio.

        • El informe de resultados que requiera ser reimpreso o modificado tendrá un costo adicional por informe, a convenir con el cliente.

        • Exceptuando un error del laboratorio, si algún resultado de ensayo no es satisfactorio y el cliente requiera que se repita el ensayo en nueva muestra o en la misma muestra, esta repetición tendrá un costo igual al cobrado inicialmente.

        • La entrega de informes de resultados se realizará cuando se confirme el pago por parte del cliente, a menos que se establezca otros términos de crédito o formas de pago.

        • El envío de preinformes se considera como entrega de resultados.

        • La aprobación escrita enviada digitalmente o firmada, la solicitud de muestreo y/o el pago por los análisis indica la aprobación en su totalidad del presente documento. Sin embargo, los análisis no se iniciarán mientras no se cumpla con todos los detalles acordados entre el laboratorio y el cliente.

        • Se esperará 30 días calendario desde el envío de preinformes de resultados para la aprobación de impresión de informes finales. Pasado este tiempo se procederá a imprimir los informes sin aprobación del cliente.

        • Para casos en los que, por pedido del cliente, no se lleguen a ingresar muestras o deban devolverse muestras analizadas, se mantendrán estas en almacenamiento en el laboratorio hasta 30 días calendario desde la fecha del pedido del cliente. Después de ese tiempo se darán de baja.
        """,
        DatosPago: "",
        ProcesoQuejas: """
        1. Recepción de la queja o reclamación de la parte interesada.
        2. Registro de la queja en el formato MC5.8-F01 (Orden de Trabajo).
        3. Se confirma si la queja se relaciona con las actividades de las que es responsable el laboratorio.
        4. En caso de confirmarse la queja, se registrará en el formato MC4.10-F01 (Indicadores gestión).
        5. Se realiza el levantamiento de acción correctiva en el formato PGG07-F01 (Informe Acción Correctiva).
        6. Se analiza si la queja presentada es aceptada o se especifica el porqué de la no aceptación.
        7. En caso de aceptar la queja, se investigan las causas que la originaron y se establecen las acciones a tomar para resolverla en el formato PGG07-F01 (Informe Acción Correctiva).
        8. Se informará al cliente de la aceptación o no de la queja o reclamación, indicando las acciones tomadas o, en su caso, la explicación de la no aceptación.
        """,
        CapacidadServicio: "ESTAMOS EN CAPACIDAD DE REALIZAR LOS ANÁLISIS COTIZADOS SIN INCONVENIENTE",
        RecepcionEntrega: "DAMOS EL SERVICIO DE RECEPCIÓN DE MUESTRAS Y ENTREGA DE RESULTADOS DENTRO DE QUITO");

    public static string Json() => JsonSerializer.Serialize(Crear(), new JsonSerializerOptions(JsonSerializerDefaults.Web));
}
