namespace PartidasWeb.Services;

public static class HorarioPeruano
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");

    public static DateTimeOffset Local(DateTimeOffset instanteUtc) => TimeZoneInfo.ConvertTime(instanteUtc, Zona);
}
