namespace PartidasWeb.Tests;

internal static class MailpitPruebas
{
    internal static int PuertoSmtp =>
        int.TryParse(Environment.GetEnvironmentVariable("PARTIDAS_TEST_MAILPIT_SMTP_PORT"), out var puerto) ? puerto : 1025;

    internal static Uri Bandeja => new("http://127.0.0.1:" +
        (int.TryParse(Environment.GetEnvironmentVariable("PARTIDAS_TEST_MAILPIT_HTTP_PORT"), out var puerto) ? puerto : 8025));
}
