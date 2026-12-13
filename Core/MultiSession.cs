namespace MeshControl.Core;

/// <summary>
/// Règles communes aux deux interfaces pour travailler sur plusieurs machines
/// à la fois : ouverture groupée de sessions et vue grille des bureaux.
/// </summary>
public static class MultiSession
{
    /// <summary>
    /// Au-delà de ce nombre de sessions ouvertes d'un coup, une confirmation
    /// liste les machines : un Ctrl+A malheureux ne doit pas ouvrir cinquante
    /// bureaux.
    /// </summary>
    public const int ConfirmThreshold = 8;

    /// <summary>
    /// Écart entre deux ouvertures d'une même série, en millisecondes : les
    /// connexions partent les unes après les autres plutôt que toutes à la
    /// fois vers le serveur et les agents.
    /// </summary>
    public const int StaggerMs = 300;

    /// <summary>Proportions supposées d'un écran distant, pour dimensionner les tuiles.</summary>
    public const double ScreenAspect = 16.0 / 9.0;

    /// <summary>
    /// Nombre de colonnes de la mosaïque qui donne les plus grandes images :
    /// on essaie chaque possibilité et on garde celle où un écran 16/9 tient
    /// le plus grand dans sa tuile. Une fenêtre large donne ainsi 3 × 2 pour
    /// six bureaux, une fenêtre haute 2 × 3.
    /// </summary>
    /// <param name="count">Nombre de tuiles.</param>
    /// <param name="width">Largeur disponible.</param>
    /// <param name="height">Hauteur disponible.</param>
    /// <param name="gap">Espace entre deux tuiles.</param>
    /// <param name="headerHeight">Hauteur de l'en-tête de chaque tuile, au-dessus de l'image.</param>
    public static int GridColumns(int count, double width, double height, double gap, double headerHeight)
    {
        if (count <= 1 || width <= 0 || height <= 0) return Math.Max(1, count);

        var best = 1;
        var bestArea = -1.0;
        for (var columns = 1; columns <= count; columns++)
        {
            var rows = (count + columns - 1) / columns;
            var tileWidth = (width - (columns - 1) * gap) / columns;
            var imageHeight = (height - (rows - 1) * gap) / rows - headerHeight;
            if (tileWidth <= 0 || imageHeight <= 0) continue;

            var imageWidth = Math.Min(tileWidth, imageHeight * ScreenAspect);
            var area = imageWidth * imageWidth / ScreenAspect;
            // À surface égale, moins de colonnes : moins de cases vides en bas.
            if (area > bestArea + 0.5)
            {
                bestArea = area;
                best = columns;
            }
        }
        return best;
    }
}
