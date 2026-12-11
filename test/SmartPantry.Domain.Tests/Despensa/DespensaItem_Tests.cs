using System;
using Shouldly;
using Xunit;

namespace SmartPantry.Despensa;

/// <summary>
/// Reglas del ítem de despensa: estado inicial, cantidades, unidad, nota privada y consumo.
/// No hereda de la base ABP para no depender de base de datos.
/// </summary>
public class DespensaItem_Tests
{
    private static DespensaItem Crear() =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null);

    [Fact]
    public void Deberia_Crear_Disponible_Y_Normalizar_La_Unidad()
    {
        var item = new DespensaItem(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            2.5m,
            "  kg  ",
            DateTime.UtcNow.Date);

        item.Estado.ShouldBe(EstadoItemDespensa.Disponible);
        item.Cantidad.ShouldBe(2.5m);
        item.Unidad.ShouldBe("kg");
        item.Nota.ShouldBeNull();
    }

    [Fact]
    public void Deberia_Rechazar_Cantidad_Negativa()
    {
        var item = Crear();

        Should.Throw<ArgumentException>(() => item.ActualizarDatos(-1, null, null));
    }

    [Fact]
    public void Deberia_Rechazar_Unidad_Demasiado_Larga()
    {
        var item = Crear();
        var larga = new string('x', DespensaConsts.MaxUnidadLength + 1);

        Should.Throw<ArgumentException>(() => item.ActualizarDatos(1, larga, null));
    }

    [Fact]
    public void Deberia_Convertir_Unidad_En_Blanco_En_Nulo()
    {
        var item = Crear();

        item.ActualizarDatos(1, "   ", null);

        item.Unidad.ShouldBeNull();
    }

    [Fact]
    public void Deberia_Normalizar_La_Nota_Y_Convertir_Blanco_En_Nulo()
    {
        var item = Crear();

        item.ActualizarNota("  abrir antes de usar  ");
        item.Nota.ShouldBe("abrir antes de usar");

        item.ActualizarNota("   ");
        item.Nota.ShouldBeNull();
    }

    [Fact]
    public void Deberia_Rechazar_Nota_Demasiado_Larga()
    {
        var item = Crear();
        var larga = new string('x', DespensaConsts.MaxNotaLength + 1);

        Should.Throw<ArgumentException>(() => item.ActualizarNota(larga));
    }

    [Fact]
    public void Deberia_Marcar_Consumido_Sin_Eliminar_Los_Datos()
    {
        var item = Crear();
        item.ActualizarNota("guardar");

        item.MarcarConsumido();

        item.Estado.ShouldBe(EstadoItemDespensa.Consumido);
        item.Nota.ShouldBe("guardar");
    }
}
