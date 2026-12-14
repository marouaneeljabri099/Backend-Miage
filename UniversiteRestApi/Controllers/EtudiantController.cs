using Microsoft.AspNetCore.Mvc;
using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Dtos;
using UniversiteDomain.Exceptions.EtudiantExceptions;
using UniversiteDomain.UseCases.EtudiantUseCases.Create;
using UniversiteDomain.UseCases.EtudiantUseCases.Get;
using UniversiteRestApi.Dtos;

namespace UniversiteRestApi.Controllers;

[ApiController]
[Route("api/etudiant")]
public sealed class EtudiantController(IRepositoryFactory repositoryFactory) : ControllerBase
{
    [HttpGet("{id:long}")]
    [ProducesResponseType<EtudiantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EtudiantDto>> GetUnEtudiant(long id)
    {
        var etudiant = await new GetEtudiantByIdUseCase(repositoryFactory).ExecuteAsync(id);
        return etudiant is null ? NotFound() : Ok(EtudiantDto.FromEntity(etudiant));
    }

    [HttpPost]
    [ProducesResponseType<EtudiantDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EtudiantDto>> PostAsync([FromBody] CreateEtudiantRequest request)
    {
        try
        {
            var useCase = new CreateEtudiantUseCase(repositoryFactory);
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
