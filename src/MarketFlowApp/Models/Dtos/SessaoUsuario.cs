namespace MarketFlowApp.Models.Dtos;

/// <summary>Identifica a conta autenticada e seu perfil para as telas e os serviços.</summary>
public sealed record SessaoUsuario(int Id, string Username, PerfilUsuario Perfil);
