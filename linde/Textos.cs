using System;
using System.Collections.Generic;
using System.Globalization;

// Every text the user reads, in every language, side by side (the same design as Aldune: no .resx, so a
// translation cannot be forgotten in one of two files). The class is split in several files by area,
// Textos.<Area>.cs; this one holds the machinery. Log lines stay in Spanish: they are for the developer.
//
// Order of the arguments of T: English, Spanish, German, French, Brazilian Portuguese, Italian, Japanese,
// Simplified Chinese. A missing translation falls back to English, never to an empty text.
static partial class Textos {
    internal sealed class Idioma {
        public readonly string Codigo, Nombre, Cultura;
        public Idioma(string codigo, string nombre, string cultura) { Codigo = codigo; Nombre = nombre; Cultura = cultura; }
        public override string ToString() { return Nombre; }
    }

    // Alphabetical by each language's own name, as in Aldune.
    internal static readonly Idioma[] Idiomas = {
        new Idioma("de", "Deutsch", "de-DE"),
        new Idioma("en", "English", "en-US"),
        new Idioma("es", "Español", "es-ES"),
        new Idioma("fr", "Français", "fr-FR"),
        new Idioma("it", "Italiano", "it-IT"),
        new Idioma("pt", "Português (Brasil)", "pt-BR"),
        new Idioma("ja", "日本語", "ja-JP"),
        new Idioma("zh", "简体中文", "zh-CN"),
    };

    // Code of the language in use; Resolver decides it at start and after a change in Settings.
    public static string Actual = "en";

    static bool Conocido(string codigo) {
        if (string.IsNullOrEmpty(codigo)) return false;
        foreach (var i in Idiomas) if (i.Codigo == codigo) return true;
        return false;
    }

    // The saved choice if it is a known language; otherwise Windows' own language if known; otherwise English.
    public static string Resolver(string elegido, string idiomaWindows) {
        return Conocido(elegido) ? elegido : Conocido(idiomaWindows) ? idiomaWindows : "en";
    }

    public static string DeWindows() {
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    }

    public static void Fijar(string elegido) {
        Actual = Resolver(elegido, DeWindows());
        try {
            foreach (var i in Idiomas)
                if (i.Codigo == Actual) { CultureInfo.CurrentCulture = new CultureInfo(i.Cultura); break; }
        } catch (Exception) { }
    }

    static string T(string en, string es, string de = null, string fr = null, string pt = null,
                    string it = null, string ja = null, string zh = null) {
        switch (Actual) {
            case "es": return es;
            case "de": return de ?? en;
            case "fr": return fr ?? en;
            case "pt": return pt ?? en;
            case "it": return it ?? en;
            case "ja": return ja ?? en;
            case "zh": return zh ?? en;
            default: return en;
        }
    }

    // Every text (public static string property, or string method taking only strings and ints) in every language,
    // to check none is empty and none still falls back to English where Spanish differs: used by the tests.
    // Returns "code:Name" for each empty one.
    internal static List<string> Vacios() {
        var vacios = new List<string>();
        string antes = Actual;
        var tipo = typeof(Textos);
        var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
        try {
            foreach (var i in Idiomas) {
                Actual = i.Codigo;
                foreach (var p in tipo.GetProperties(flags))
                    if (p.PropertyType == typeof(string) && string.IsNullOrEmpty((string)p.GetValue(null, null)))
                        vacios.Add(i.Codigo + ":" + p.Name);
                foreach (var m in tipo.GetMethods(flags)) {
                    if (m.ReturnType != typeof(string) || m.IsSpecialName || m.Name == "Resolver" || m.Name == "DeWindows") continue;
                    var parametros = m.GetParameters();
                    var args = new object[parametros.Length];
                    bool valido = true;
                    for (int k = 0; k < args.Length; k++) {
                        if (parametros[k].ParameterType == typeof(string)) args[k] = "x";
                        else if (parametros[k].ParameterType == typeof(int)) args[k] = 1;
                        else valido = false;
                    }
                    if (valido && string.IsNullOrEmpty((string)m.Invoke(null, args))) vacios.Add(i.Codigo + ":" + m.Name);
                }
            }
        } finally { Actual = antes; }
        return vacios;
    }

    // Mistakes a translator can make that Vacios does not see, for the tests. Returns "code:Name: what" for each:
    //  - a text with arguments that drops one of them (the marker "ZQ" or 7777 must reach the result);
    //  - two controls of the Settings window sharing the same Alt-letter in one language.
    internal static List<string> Incoherencias() {
        var problemas = new List<string>();
        string antes = Actual;
        var tipo = typeof(Textos);
        var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
        var ajustes = new[] { "AjustesAtajo", "AjustesOrden", "AjustesMonitores", "AjustesColocar", "AjustesSoloAlReabrir", "AjustesDevolverSiempre", "AjustesTodas", "AjustesInicio",
            "AjustesExcluir", "AjustesAtajosDisp", "AjustesGuardar", "AjustesBuscar", "AjustesRestaurar" };
        try {
            foreach (var i in Idiomas) {
                Actual = i.Codigo;
                foreach (var m in tipo.GetMethods(flags)) {
                    if (m.ReturnType != typeof(string) || m.IsSpecialName || m.Name == "Resolver" || m.Name == "DeWindows") continue;
                    var parametros = m.GetParameters();
                    var args = new object[parametros.Length];
                    bool valido = true;
                    for (int k = 0; k < args.Length; k++) {
                        if (parametros[k].ParameterType == typeof(string)) args[k] = "ZQ" + k;
                        else if (parametros[k].ParameterType == typeof(int)) args[k] = 7770 + k;
                        else valido = false;
                    }
                    if (!valido || args.Length == 0) continue;
                    string texto = (string)m.Invoke(null, args);
                    for (int k = 0; k < args.Length; k++)
                        if (texto.IndexOf(args[k].ToString(), StringComparison.Ordinal) < 0)
                            problemas.Add(i.Codigo + ":" + m.Name + ": falta el argumento " + k);
                }
                var usadas = new Dictionary<char, string>();
                foreach (string nombre in ajustes) {
                    var p = tipo.GetProperty(nombre, flags);
                    if (p == null) { problemas.Add("?:" + nombre + ": no existe"); continue; }
                    string texto = (string)p.GetValue(null, null);
                    int pos = texto.IndexOf('&');
                    if (pos < 0 || pos + 1 >= texto.Length) continue;
                    char letra = char.ToUpperInvariant(texto[pos + 1]);
                    string otro;
                    if (usadas.TryGetValue(letra, out otro)) problemas.Add(i.Codigo + ":" + nombre + ": la letra " + letra + " ya es de " + otro);
                    else usadas[letra] = nombre;
                }
            }
        } finally { Actual = antes; }
        return problemas;
    }
}
