/// <summary>
/// Define la perspectiva o formato visual requerido por un minijuego.
/// Permite solicitar la marioneta correcta según las necesidades de gameplay.
/// </summary>
public enum PuppetViewProfile
{
    SideView,  // Perfil lateral (Ej: Flappy Bird, Endless Runner)
    TopDown,   // Vista cenital/desde arriba (Ej: Laberinto, Carreras)
    HeadOnly,  // Representación simplificada/Solo cabeza (Ej: Puzzles, Match-3)
    FullBodyUI // Cuerpo completo para menús de celebración o UI
}