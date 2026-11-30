using TiempoUbicacionApp.Core;
using TiempoUbicacionApp.Services;

namespace TiempoUbicacionApp.Helpers
{
    /// <summary>
    /// Helper para construir URLs de mapas y parsear coordenadas.
    /// </summary>
    public static class CoordinatesHelper
    {
        /// <summary>
        /// Construye la URL del mapa según el proveedor configurado por el usuario.
        /// </summary>
        /// <param name="settingsService">Servicio de configuración inyectado desde el componente.</param>
        public static async Task<string?> GetMapUrlAsync(
            string latStr,
            string lonStr,
            ISettingsService settingsService,
            int zoom = 15,
            bool isEmbedded = true)
        {
            var provider = await settingsService.GetMapProviderAsync();

            return provider switch
            {
                MapProvider.Google => GetGoogleMapsUrl(latStr, lonStr, zoom, isEmbedded),
                MapProvider.OpenStreetMap => GetOSMEmbedUrl(latStr, lonStr, zoom),
                _ => GetOSMEmbedUrl(latStr, lonStr, zoom)
            };
        }

        /// <summary>
        /// Intenta parsear una coordenada en múltiples formatos:
        /// - Decimal:          "40.859167" / "-2.196667"
        /// - DMS con símbolos: "41º 03' 34'' N" / "41°03'34\"N"
        /// - DMS con puntos:   "40.51.33 N"  (interpreta como 40°51'33")
        /// - DMS con ":"       "40:51:33 N"
        /// - Palabras ES:      Norte / Sur / Este / Oeste
        /// </summary>
        public static bool TryParseCoordinate(string input, out double value) =>
            Coordinates.TryParseCoordinate(input, out value);

        /// <summary>
        /// Construye URL de Google Maps.
        /// </summary>
        public static string? GetGoogleMapsUrl(
            string latStr, string lonStr,
            int zoom = 15, bool isEmbebed = true) =>
            Coordinates.GetGoogleMapsUrl(latStr, lonStr, zoom, isEmbebed);

        /// <summary>
        /// Construye URL de OpenStreetMap embed.
        /// </summary>
        public static string? GetOSMEmbedUrl(string latStr, string lonStr, int zoom = 15) =>
            Coordinates.GetOSMEmbedUrl(latStr, lonStr, zoom);

        /// <summary>
        /// Convierte una coordenada decimal a formato grados°minutos'segundos" DIR
        /// usando el mismo estilo que el resto de la aplicación.
        /// Ejemplos: 40.859167 → "40°51'33\" N"  |  -2.196667 → "2°11'48\" O"
        /// </summary>
        public static string DecimalToDms(double coordinate, bool isLatitude) =>
            Coordinates.DecimalToDms(coordinate, isLatitude);
    }
}
