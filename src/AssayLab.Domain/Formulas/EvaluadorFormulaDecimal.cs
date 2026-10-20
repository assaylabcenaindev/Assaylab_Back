using System.Globalization;

namespace AssayLab.Domain.Formulas;

public sealed class FormulaEvaluacionException(string codigo, string message) : Exception(message)
{
    public string Codigo { get; } = codigo;
}

public sealed class EvaluadorFormulaDecimal
{
    public const int MaximoNodos = 256;
    public const int MaximaProfundidad = 32;

    public void Validar(string expresion, IEnumerable<string> variablesDeclaradas)
    {
        var variables = PrepararVariables(variablesDeclaradas);
        var raiz = new Analizador(expresion, variables).Analizar();
        raiz.Validar(new Limites());
    }

    public decimal Evaluar(
        string expresion,
        IReadOnlyDictionary<string, decimal> valores,
        int escalaResultado,
        IEnumerable<string>? variablesDeclaradas = null)
    {
        ArgumentNullException.ThrowIfNull(valores);
        if (escalaResultado is < 0 or > 12)
            throw new ArgumentOutOfRangeException(nameof(escalaResultado));
        var variables = PrepararVariables(variablesDeclaradas ?? valores.Keys);
        var raiz = new Analizador(expresion, variables).Analizar();
        raiz.Validar(new Limites());
        try
        {
            var resultado = raiz.Evaluar(valores);
            return Math.Round(resultado, escalaResultado, MidpointRounding.AwayFromZero);
        }
        catch (DivideByZeroException)
        {
            throw new FormulaEvaluacionException("FORMULA_DIVISION_CERO", "La fórmula intentó dividir por cero.");
        }
        catch (OverflowException)
        {
            throw new FormulaEvaluacionException("FORMULA_DESBORDAMIENTO", "El cálculo excede la precisión decimal permitida.");
        }
    }

    private static HashSet<string> PrepararVariables(IEnumerable<string> nombres)
    {
        ArgumentNullException.ThrowIfNull(nombres);
        return nombres.ToHashSet(StringComparer.Ordinal);
    }

    private sealed class Analizador
    {
        private readonly string texto;
        private readonly HashSet<string> variables;
        private int posicion;
        private Token actual;

        public Analizador(string expresion, HashSet<string> variables)
        {
            if (string.IsNullOrWhiteSpace(expresion))
                throw new FormulaEvaluacionException("FORMULA_VACIA", "La expresión es obligatoria.");
            if (expresion.Length > 2000)
                throw new FormulaEvaluacionException("FORMULA_DEMASIADO_LARGA", "La expresión supera 2000 caracteres.");
            texto = expresion;
            this.variables = variables;
            actual = SiguienteToken();
        }

        public Nodo Analizar()
        {
            var resultado = Expresion();
            if (actual.Tipo != TipoToken.Fin)
                Error("FORMULA_SINTAXIS", $"Token inesperado en la posición {actual.Posicion}.");
            return resultado;
        }

        private Nodo Expresion()
        {
            var izquierda = Termino();
            while (actual.Tipo is TipoToken.Mas or TipoToken.Menos)
            {
                var operador = actual.Tipo;
                Avanzar();
                izquierda = new Binario(operador, izquierda, Termino());
            }
            return izquierda;
        }

        private Nodo Termino()
        {
            var izquierda = Unario();
            while (actual.Tipo is TipoToken.Por or TipoToken.Dividir or TipoToken.Modulo)
            {
                var operador = actual.Tipo;
                Avanzar();
                izquierda = new Binario(operador, izquierda, Unario());
            }
            return izquierda;
        }

        private Nodo Unario()
        {
            if (actual.Tipo is TipoToken.Mas or TipoToken.Menos)
            {
                var operador = actual.Tipo;
                Avanzar();
                return new Unario(operador, Unario());
            }
            return Primario();
        }

        private Nodo Primario()
        {
            if (actual.Tipo == TipoToken.Numero)
            {
                var token = actual;
                Avanzar();
                if (!decimal.TryParse(token.Texto, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                        CultureInfo.InvariantCulture, out var valor))
                    Error("FORMULA_NUMERO_INVALIDO", $"Número inválido en la posición {token.Posicion}.");
                return new Constante(valor);
            }
            if (actual.Tipo == TipoToken.Identificador)
            {
                var nombre = actual.Texto;
                Avanzar();
                if (actual.Tipo == TipoToken.ParentesisAbre)
                    return Funcion(nombre);
                if (!variables.Contains(nombre))
                    Error("FORMULA_VARIABLE_NO_DECLARADA", $"La variable '{nombre}' no está declarada.");
                return new Variable(nombre);
            }
            if (actual.Tipo == TipoToken.ParentesisAbre)
            {
                Avanzar();
                var interno = Expresion();
                Consumir(TipoToken.ParentesisCierra);
                return interno;
            }
            Error("FORMULA_SINTAXIS", $"Se esperaba un valor en la posición {actual.Posicion}.");
            throw new InvalidOperationException();
        }

        private Nodo Funcion(string nombre)
        {
            Consumir(TipoToken.ParentesisAbre);
            var argumentos = new List<Nodo>();
            if (actual.Tipo != TipoToken.ParentesisCierra)
            {
                do
                {
                    argumentos.Add(Expresion());
                    if (actual.Tipo != TipoToken.Coma) break;
                    Avanzar();
                } while (true);
            }
            Consumir(TipoToken.ParentesisCierra);
            var normalizado = nombre.ToUpperInvariant();
            var aridadValida = normalizado switch
            {
                "ABS" => argumentos.Count == 1,
                "MIN" or "MAX" => argumentos.Count >= 2,
                "ROUND" => argumentos.Count == 2,
                _ => false,
            };
            if (!aridadValida)
                Error("FORMULA_FUNCION_NO_PERMITIDA", $"La función '{nombre}' no está permitida o tiene una cantidad inválida de argumentos.");
            return new Funcion(normalizado, argumentos);
        }

        private void Consumir(TipoToken esperado)
        {
            if (actual.Tipo != esperado)
                Error("FORMULA_SINTAXIS", $"Token inválido en la posición {actual.Posicion}.");
            Avanzar();
        }

        private void Avanzar() => actual = SiguienteToken();

        private Token SiguienteToken()
        {
            while (posicion < texto.Length && char.IsWhiteSpace(texto[posicion])) posicion++;
            if (posicion >= texto.Length) return new Token(TipoToken.Fin, string.Empty, posicion);
            var inicio = posicion;
            var caracter = texto[posicion++];
            var simple = caracter switch
            {
                '+' => TipoToken.Mas,
                '-' => TipoToken.Menos,
                '*' => TipoToken.Por,
                '/' => TipoToken.Dividir,
                '%' => TipoToken.Modulo,
                '(' => TipoToken.ParentesisAbre,
                ')' => TipoToken.ParentesisCierra,
                ',' => TipoToken.Coma,
                _ => (TipoToken?)null,
            };
            if (simple is not null) return new Token(simple.Value, caracter.ToString(), inicio);
            if (char.IsAsciiLetter(caracter) || caracter == '_')
            {
                while (posicion < texto.Length && (char.IsAsciiLetterOrDigit(texto[posicion]) || texto[posicion] == '_')) posicion++;
                return new Token(TipoToken.Identificador, texto[inicio..posicion], inicio);
            }
            if (char.IsAsciiDigit(caracter) || caracter == '.')
            {
                var encontroPunto = caracter == '.';
                while (posicion < texto.Length && char.IsAsciiDigit(texto[posicion])) posicion++;
                if (!encontroPunto && posicion < texto.Length && texto[posicion] == '.')
                {
                    posicion++;
                    while (posicion < texto.Length && char.IsAsciiDigit(texto[posicion])) posicion++;
                }
                if (posicion < texto.Length && texto[posicion] is 'e' or 'E')
                {
                    posicion++;
                    if (posicion < texto.Length && texto[posicion] is '+' or '-') posicion++;
                    while (posicion < texto.Length && char.IsAsciiDigit(texto[posicion])) posicion++;
                }
                return new Token(TipoToken.Numero, texto[inicio..posicion], inicio);
            }
            Error("FORMULA_CARACTER_NO_PERMITIDO", $"El carácter '{caracter}' no está permitido.");
            throw new InvalidOperationException();
        }

        private static void Error(string codigo, string mensaje) => throw new FormulaEvaluacionException(codigo, mensaje);
    }

    private sealed class Limites
    {
        private int nodos;
        public void Visitar(int profundidad)
        {
            nodos++;
            if (nodos > MaximoNodos)
                throw new FormulaEvaluacionException("FORMULA_COMPLEJIDAD", $"La fórmula supera {MaximoNodos} nodos.");
            if (profundidad > MaximaProfundidad)
                throw new FormulaEvaluacionException("FORMULA_PROFUNDIDAD", $"La fórmula supera {MaximaProfundidad} niveles.");
        }
    }

    private abstract record Nodo
    {
        public abstract decimal Evaluar(IReadOnlyDictionary<string, decimal> valores);
        public abstract void Validar(Limites limites, int profundidad = 1);
    }

    private sealed record Constante(decimal Valor) : Nodo
    {
        public override decimal Evaluar(IReadOnlyDictionary<string, decimal> valores) => Valor;
        public override void Validar(Limites limites, int profundidad = 1) => limites.Visitar(profundidad);
    }

    private sealed record Variable(string Nombre) : Nodo
    {
        public override decimal Evaluar(IReadOnlyDictionary<string, decimal> valores) => valores.TryGetValue(Nombre, out var valor)
            ? valor
            : throw new FormulaEvaluacionException("FORMULA_VARIABLE_FALTANTE", $"Falta el valor de la variable '{Nombre}'.");
        public override void Validar(Limites limites, int profundidad = 1) => limites.Visitar(profundidad);
    }

    private sealed record Unario(TipoToken Operador, Nodo Operando) : Nodo
    {
        public override decimal Evaluar(IReadOnlyDictionary<string, decimal> valores) => Operador == TipoToken.Menos
            ? checked(-Operando.Evaluar(valores))
            : Operando.Evaluar(valores);
        public override void Validar(Limites limites, int profundidad = 1)
        {
            limites.Visitar(profundidad);
            Operando.Validar(limites, profundidad + 1);
        }
    }

    private sealed record Binario(TipoToken Operador, Nodo Izquierda, Nodo Derecha) : Nodo
    {
        public override decimal Evaluar(IReadOnlyDictionary<string, decimal> valores)
        {
            var izquierda = Izquierda.Evaluar(valores);
            var derecha = Derecha.Evaluar(valores);
            return Operador switch
            {
                TipoToken.Mas => checked(izquierda + derecha),
                TipoToken.Menos => checked(izquierda - derecha),
                TipoToken.Por => checked(izquierda * derecha),
                TipoToken.Dividir => izquierda / derecha,
                TipoToken.Modulo => izquierda % derecha,
                _ => throw new InvalidOperationException("Operador no soportado."),
            };
        }
        public override void Validar(Limites limites, int profundidad = 1)
        {
            limites.Visitar(profundidad);
            Izquierda.Validar(limites, profundidad + 1);
            Derecha.Validar(limites, profundidad + 1);
        }
    }

    private sealed record Funcion(string Nombre, IReadOnlyList<Nodo> Argumentos) : Nodo
    {
        public override decimal Evaluar(IReadOnlyDictionary<string, decimal> valores)
        {
            var evaluados = Argumentos.Select(x => x.Evaluar(valores)).ToArray();
            return Nombre switch
            {
                "ABS" => Math.Abs(evaluados[0]),
                "MIN" => evaluados.Min(),
                "MAX" => evaluados.Max(),
                "ROUND" => Redondear(evaluados),
                _ => throw new InvalidOperationException("Función no soportada."),
            };
        }

        private static decimal Redondear(decimal[] argumentos)
        {
            if (argumentos[1] != decimal.Truncate(argumentos[1]) || argumentos[1] is < 0 or > 12)
                throw new FormulaEvaluacionException("FORMULA_ESCALA_INVALIDA", "ROUND requiere una escala entera entre 0 y 12.");
            return Math.Round(argumentos[0], decimal.ToInt32(argumentos[1]), MidpointRounding.AwayFromZero);
        }

        public override void Validar(Limites limites, int profundidad = 1)
        {
            limites.Visitar(profundidad);
            foreach (var argumento in Argumentos) argumento.Validar(limites, profundidad + 1);
        }
    }

    private readonly record struct Token(TipoToken Tipo, string Texto, int Posicion);
    private enum TipoToken { Fin, Numero, Identificador, Mas, Menos, Por, Dividir, Modulo, ParentesisAbre, ParentesisCierra, Coma }
}
