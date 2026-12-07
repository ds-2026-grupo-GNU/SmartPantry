namespace SmartPantry.Preferencias;

public static class PreferenciaAlimentariaConsts
{
    public const int MaxAlergenosLength = 1024;
    public const int MaxIngredientesLength = 2048;
    public const int MaxTerminoLength = 64;

    // RF-13: el umbral puede configurarse por usuario. Se fija un valor documentado por defecto.
    public const int DiasUmbralVencimientoPorDefecto = 3;
    public const int MinDiasUmbralVencimiento = 0;
    public const int MaxDiasUmbralVencimiento = 30;
}
