namespace SmartPantry.Permissions;

public static class SmartPantryPermissions
{
    public const string GroupName = "SmartPantry";


    public static class Books
    {
        public const string Default = GroupName + ".Books";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
    }

    public static class Authors
    {
        public const string Default = GroupName + ".Authors";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
    }

    // HU-05: métricas de integración visibles sólo para administradores.
    public static class Metricas
    {
        public const string Default = GroupName + ".Metricas";
    }
}
