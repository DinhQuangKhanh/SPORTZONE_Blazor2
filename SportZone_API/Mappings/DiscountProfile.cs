using AutoMapper;
using SportZone.Shared.DTOs;
using SportZone_API.Models;

namespace SportZone_API.Mappings
{
    public class DiscountProfile : Profile
    {
        public DiscountProfile()
        {
            CreateMap<DiscountDto, Discount>();
        }
    }
}
