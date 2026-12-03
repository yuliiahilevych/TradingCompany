using AutoMapper;
using Store.Mvc.Models;
using StoreDTO;

namespace Store.Mvc.Mapping;

public class DtoToViewModelProfile : Profile
{
    public const string CategoryNamesKey = "CategoryNames";

    public DtoToViewModelProfile()
    {
        CreateMap<ProductDTO, ProductDisplayViewModel>()
            .ForMember(dest => dest.CategoryName, opt => opt.MapFrom((src, _, _, context) =>
                ((IReadOnlyDictionary<int, string>)context.Items[CategoryNamesKey])
                    .GetValueOrDefault(src.CategoryId, "—")));

        CreateMap<PriceHistoryDTO, PriceHistoryItemViewModel>();
        CreateMap<CategoryDTO, CategoryDisplayViewModel>();
    }
}
