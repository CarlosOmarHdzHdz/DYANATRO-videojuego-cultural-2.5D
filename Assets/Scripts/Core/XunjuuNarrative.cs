using System;
using System.Collections.Generic;

// One authored story connects the introduction, mission transitions and ending.
// It describes game fiction and never supplies unreviewed Mazahua translations.
public static class XunjuuNarrative
{
    public enum Illustration { Village, ShadowVillage, Flower, Knowledge, Logo }
    public sealed class Beat
    {
        public readonly string Title, Body;
        public readonly Illustration Picture;
        public Beat(string title,string body,Illustration picture){Title=title;Body=body;Picture=picture;}
    }
    public static readonly IReadOnlyList<Beat> Prologue=Array.AsReadOnly(new[]{
        new Beat("LO QUE NO DEBE CALLARSE",
            "Al volver por los caminos de su comunidad, DYANATR’O descubre que algunas palabras ya no se escuchan como antes. Recuerda lo aprendido en casa: la memoria vive cuando se comparte. Decide reunir lo que aún reconoce y volver para contarlo.",Illustration.Village),
        new Beat("EL OLVIDO TOMA FORMA",
            "En esta aventura, las historias que dejan de contarse se vuelven sombras. Cubren los senderos y dispersan a los animales. DYANATR’O comprende que vencerlas no bastará: también tendrá que reconocer las palabras y los saberes del territorio.",Illustration.ShadowVillage),
        new Beat("CINCO FLORES, CINCO PALABRAS",
            "Una flor de memoria brilla junto al camino. Su bordado guarda una palabra. Hay cinco repartidas por el territorio: al reunirlas en su morral, DYANATR’O podrá conservarlas y dar el primer paso para volver a nombrar lo que lo rodea.",Illustration.Flower),
        new Beat("APRENDER ANTES DE AVANZAR",
            "Más adelante encontrará seis animales que deberá registrar sin dañarlos. En el huerto aprenderá a distinguir las plantas y a preparar una infusión del juego. Cada aprendizaje lo ayudará a cuidar su recorrido antes de entrar en el claro de las sombras.",Illustration.Knowledge),
        new Beat("LA PROMESA DEL REGRESO",
            "Una presencia llamada Ocelotl guarda el último paso entre las sombras. DYANATR’O deberá abrir ese camino y regresar con las palabras y los conocimientos reunidos. Su promesa es sencilla: no dejarlos guardados en el morral, sino compartirlos.",Illustration.Logo)
    });
    public static readonly IReadOnlyList<Beat> Epilogue=Array.AsReadOnly(new[]{
        new Beat("EL SENDERO VUELVE A ABRIRSE",
            "Al disiparse Ocelotl, las sombras dejan libre el camino. DYANATR’O conserva en su morral las palabras reunidas y recuerda las especies y las plantas que aprendió a reconocer. Ha llegado el momento de volver.",Illustration.Village),
        new Beat("LO APRENDIDO NECESITA OTRAS VOCES",
            "Lo conseguido no queda en una victoria. DYANATR’O vuelve dispuesto a compartir las palabras y los conocimientos del recorrido. La memoria no termina con el viaje: continúa cuando alguien la escucha y la transmite.",Illustration.Knowledge),
        new Beat("EL REGRESO ES UN COMIENZO",
            "El camino de esta aventura queda abierto. En la ludoteca puedes volver a las fichas descubiertas y seguir practicando. Llevar lo aprendido a otras personas es la promesa que DYANATR’O trae de regreso.",Illustration.Logo)
    });
    public const string TutorialAfter="Busca las cinco flores de memoria y guarda sus palabras en el morral. Después reconocerás seis animales y visitarás el huerto. Cada paso te prepara para abrir el camino de regreso.";
    public const string FlowersComplete="Recuperaste las cinco palabras del camino.\nAhora reconoce a los habitantes del territorio.";
    public const string FaunaComplete="La fauna ya tiene un lugar en tu memoria.\nVe al huerto y prepara lo necesario para continuar.";
    public const string PreparationComplete="El morral está listo. Recibes el Macuahuitl.\nAbre el paso entre las cinco sombras del camino.";
    public const string ShadowsComplete="El sendero se abre, pero queda una última sombra.\nOcelotl te espera. Usa E para el giro protector.";
    public const string RouteComplete="Ocelotl ha caído. El camino vuelve a abrirse.\nComparte lo aprendido: la memoria sigue contigo.";
}
