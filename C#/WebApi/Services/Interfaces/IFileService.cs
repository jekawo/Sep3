using WebApi.Models;

namespace WebApi.Services.Interfaces;


public interface IFileService
{
    Task<StoredFile> Upload(IFormFile file);
}