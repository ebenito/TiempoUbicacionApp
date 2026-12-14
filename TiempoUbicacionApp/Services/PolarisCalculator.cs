namespace TiempoUbicacionApp.Services
{
    /// <summary>
    /// Resultado del cálculo de la posición de Polaris para un lugar y un instante.
    /// </summary>
    public record PolarisInfo(
        double RaHours,            // Ascensión recta de Polaris (época de la fecha)
        double DecDeg,             // Declinación de Polaris (época de la fecha)
        double SeparationArcmin,   // Distancia de Polaris al polo norte celeste
        double LstHours,           // Tiempo sidéreo local
        double HourAngleHours,     // Ángulo horario de Polaris (0..24 h)
        double AltDeg,             // Altura de Polaris sobre el horizonte
        double AzDeg,              // Azimut de Polaris (0 = N, 90 = E)
        double ClockScope,         // Posición horaria 0..12 en el visor polar (imagen espejo, como SynScan)
        double ClockSky);          // Posición horaria 0..12 mirando al norte a simple vista

    /// <summary>
    /// Cálculo de la posición de Polaris para alinear una montura ecuatorial.
    /// Precisión: ~1 arcmin (no incluye nutación ni aberración), de sobra para un visor polar.
    /// </summary>
    public static class PolarisCalculator
    {
        // Polaris, J2000
        private const double Ra2000Deg = 37.954542;   // 02h 31m 49.09s
        private const double Dec2000Deg = 89.264109;  // +89° 15' 50.8"
        // Movimiento propio (arcsec/año)
        private const double PmRaArcsec = 0.04448;    // μα·cosδ
        private const double PmDecArcsec = -0.01185;

        private static double Rad(double d) => d * Math.PI / 180.0;
        private static double Deg(double r) => r * 180.0 / Math.PI;
        private static double Norm360(double d) { d %= 360.0; return d < 0 ? d + 360.0 : d; }

        public static PolarisInfo Compute(double latDeg, double lonEastDeg, DateTime utc)
        {
            double jd = utc.ToOADate() + 2415018.5;
            double d = jd - 2451545.0;
            double T = d / 36525.0;
            double years = T * 100.0;

            // Movimiento propio desde J2000
            double a0 = Ra2000Deg + PmRaArcsec / Math.Cos(Rad(Dec2000Deg)) * years / 3600.0;
            double d0 = Dec2000Deg + PmDecArcsec * years / 3600.0;

            // Precesión J2000 -> época de la fecha (Meeus cap. 21)
            double zeta = Rad((2306.2181 * T + 0.30188 * T * T + 0.017998 * T * T * T) / 3600.0);
            double z = Rad((2306.2181 * T + 1.09468 * T * T + 0.018203 * T * T * T) / 3600.0);
            double theta = Rad((2004.3109 * T - 0.42665 * T * T - 0.041833 * T * T * T) / 3600.0);

            double a0r = Rad(a0), d0r = Rad(d0);
            double A = Math.Cos(d0r) * Math.Sin(a0r + zeta);
            double B = Math.Cos(theta) * Math.Cos(d0r) * Math.Cos(a0r + zeta) - Math.Sin(theta) * Math.Sin(d0r);
            double C = Math.Sin(theta) * Math.Cos(d0r) * Math.Cos(a0r + zeta) + Math.Cos(theta) * Math.Sin(d0r);

            double raDeg = Norm360(Deg(Math.Atan2(A, B)) + Deg(z));
            double decDeg = Deg(Math.Asin(C));

            // Tiempo sidéreo
            double gmst = Norm360(280.46061837 + 360.98564736629 * d + 0.000387933 * T * T - T * T * T / 38710000.0);
            double lst = Norm360(gmst + lonEastDeg);
            double haDeg = Norm360(lst - raDeg);
            double haHours = haDeg / 15.0;

            // Altura y azimut
            double phi = Rad(latDeg), dec = Rad(decDeg), H = Rad(haDeg);
            double sinAlt = Math.Sin(phi) * Math.Sin(dec) + Math.Cos(phi) * Math.Cos(dec) * Math.Cos(H);
            double alt = Deg(Math.Asin(sinAlt));
            double y = -Math.Cos(dec) * Math.Sin(H);
            double x = Math.Sin(dec) * Math.Cos(phi) - Math.Cos(dec) * Math.Sin(phi) * Math.Cos(H);
            double az = Norm360(Deg(Math.Atan2(y, x)));

            // Posición horaria: 12 h de ángulo horario = 6 "horas" de reloj... (1 hora de reloj = 2 h de AH)
            double clockScope = Mod12(12.0 + haHours / 2.0);
            double clockSky = Mod12(12.0 - haHours / 2.0);

            return new PolarisInfo(
                RaHours: raDeg / 15.0,
                DecDeg: decDeg,
                SeparationArcmin: (90.0 - decDeg) * 60.0,
                LstHours: lst / 15.0,
                HourAngleHours: haHours,
                AltDeg: alt,
                AzDeg: az,
                ClockScope: clockScope,
                ClockSky: clockSky);
        }

        private static double Mod12(double v) { v %= 12.0; return v < 0 ? v + 12.0 : v; }

        // ── Formato ──────────────────────────────────────────────────────────

        /// <summary>Horas decimales -> "21h 27mn"</summary>
        public static string FormatHm(double hours)
        {
            int totalMin = (int)Math.Round(hours * 60.0) % (24 * 60);
            return $"{totalMin / 60}h {totalMin % 60:00}mn";
        }

        /// <summary>Posición de reloj 0..12 -> "10:36"</summary>
        public static string FormatClock(double clock)
        {
            int mins = (int)Math.Round(clock * 60.0) % 720;
            int h = mins / 60;
            if (h == 0) h = 12;
            return $"{h}:{mins % 60:00}";
        }
    }
}
