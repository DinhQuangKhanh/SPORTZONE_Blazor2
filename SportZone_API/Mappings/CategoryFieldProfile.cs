using AutoMapper;
using SportZone_API.Models;
using SportZone.Shared.DTOs;

public class CategoryFieldProfile : Profile
{
    public CategoryFieldProfile()
    {
        CreateMap<CategoryField, CategoryFieldDto>();
    }
}
