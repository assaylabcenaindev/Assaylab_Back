namespace AssayLab.Api.Identidad;

public sealed record CredencialesLogin(string Email, string Clave);
public sealed record CambioClave(string ClaveActual, string NuevaClave);
public sealed record RecuperarClave(string Email);
public sealed record RestablecerClave(string Token, string NuevaClave);
public sealed record RecuperacionAceptada(string Mensaje);
public sealed record CrearUsuario(string Nombre, string Email, IReadOnlyCollection<string> Roles, string ClaveInicial);
public sealed record UsuarioCreadoRespuesta(Guid Id);
public sealed record EditarUsuario(string Nombre, IReadOnlyCollection<string> Roles, bool Activo, string? Email = null);
public sealed record UsuarioRespuesta(Guid Id, string Nombre, string Email, IReadOnlyCollection<string> Roles, IReadOnlyCollection<string> Permisos, bool RequiereCambioClave, bool Activo);
public sealed record RolPermisosRespuesta(string Codigo, string Nombre, string Proposito, IReadOnlyCollection<string> Puede, IReadOnlyCollection<string> NoPuede, IReadOnlyCollection<string> Permisos, bool Personalizado = false);
public sealed record SesionRespuesta(string AccessToken, int ExpiresIn, UsuarioRespuesta Usuario);
