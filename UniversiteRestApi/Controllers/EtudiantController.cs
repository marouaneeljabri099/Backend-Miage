using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniversiteDomain.Entities;
using UniversiteRestApi.Security;
using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Dtos;
using UniversiteDomain.Exceptions.EtudiantExceptions;
using UniversiteDomain.UseCases.EtudiantUseCases.Create;
using UniversiteDomain.UseCases.EtudiantUseCases.Get;
using UniversiteRestApi.Dtos;

namespace UniversiteRestApi.Controllers;

[ApiController]
[Authorize]
[Route("api/etudiant")]
public sealed class EtudiantController(IRepositoryFactory repositoryFactory) : ControllerBase
{
    [HttpGet("{id:long}")]
    [ProducesResponseType<EtudiantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EtudiantDto>> GetUnEtudiant(long id)
    {
        var useCase = new GetEtudiantByIdUseCase(repositoryFactory);
        if (!RequestRoles().Any(role => useCase.IsAuthorized(role, EtudiantConnecte(), id))) return Forbid();
        var etudiant = await useCase.ExecuteAsync(id);
        return etudiant is null ? NotFound() : Ok(EtudiantDto.FromEntity(etudiant));
    }

    [HttpGet("complet/{id:long}")]
    public async Task<ActionResult<EtudiantCompletDto>> GetUnEtudiantComplet(long id)
    {
        var useCase = new GetEtudiantCompletUseCase(repositoryFactory);
        if (!RequestRoles().Any(role => useCase.IsAuthorized(role, EtudiantConnecte(), id))) return Forbid();
        var dto = await useCase.ExecuteAsync(id);
        return dto is null ? NotFound() : Ok(dto);
    }

    private IEnumerable<string> RequestRoles() => User.FindAll(JwtAccess.Role).Select(c => c.Value);
    private long? EtudiantConnecte() => long.TryParse(User.FindFirst(JwtAccess.EtudiantId)?.Value, out var id) ? id : null;

    [HttpPost]
    [ProducesResponseType<EtudiantDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EtudiantDto>> PostAsync([FromBody] CreateEtudiantRequest request)
    {
        try
        {
            var useCase = new CreateEtudiantUseCase(repositoryFactory);
            if (!RequestRoles().Any(useCase.IsAuthorized)) return Forbid();
            var etudiant = await useCase.ExecuteAsync(request.NumEtud.Trim(), request.Nom.Trim(),
                request.Prenom.Trim(), request.Email.Trim());
            var dto = EtudiantDto.FromEntity(etudiant);
            return CreatedAtAction(nameof(GetUnEtudiant), new { id = dto.Id }, dto);
        }
        catch (DuplicateNumEtudException ex)
        {
            ModelState.AddModelError("numEtud", ex.Message);
        }
        catch (DuplicateEmailException ex)
        {
            ModelState.AddModelError("email", ex.Message);
        }
        catch (InvalidEmailException ex)
        {
            ModelState.AddModelError("email", ex.Message);
        }
        catch (InvalidNomEtudiantException ex)
        {
            ModelState.AddModelError("nom", ex.Message);
        }
        return ValidationProblem();
    }
}
