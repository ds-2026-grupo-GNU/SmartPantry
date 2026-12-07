namespace SmartPantry.Despensa;

public static class DespensaConsts
{
    // Regla de aviso de vencimiento (RF-15): se avisa cuando faltan DiasUmbralAvisoVencimiento
    // días o menos (umbral inclusivo). Es el valor por defecto documentado; el usuario puede
    // configurar su propio umbral en sus preferencias (RF-13).
    public const int DiasUmbralAvisoVencimiento = 3;

    // Largo máximo de la unidad de un ítem (TP10). Lo usan el DTO, el dominio y la base.
    public const int MaxUnidadLength = 32;

    // RF-14: nota privada del usuario sobre un ítem de su despensa.
    public const int MaxNotaLength = 1000;
}
