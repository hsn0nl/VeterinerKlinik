using Microsoft.Extensions.Caching.Memory;

namespace VeterinerKlinik.Web.Services.Common;

public static class CacheKeys
{
    public const string ActiveClinics = "catalog:clinics:active";
    public const string AllClinics = "catalog:clinics:all";
    public const string ActiveServices = "catalog:services:active";
    public const string AllServices = "catalog:services:all";
    public const string Specializations = "catalog:specializations:all";
    public const string ActiveVeterinarians = "catalog:vets:active";
    public const string AllVeterinarians = "catalog:vets:all";

    public static void InvalidateClinicCatalog(IMemoryCache cache)
    {
        cache.Remove(ActiveClinics);
        cache.Remove(AllClinics);
        cache.Remove(ActiveServices);
        cache.Remove(AllServices);
        InvalidateVeterinarians(cache);
    }

    public static void InvalidateServices(IMemoryCache cache)
    {
        cache.Remove(ActiveServices);
        cache.Remove(AllServices);
        cache.Remove(ActiveClinics);
        cache.Remove(AllClinics);
        InvalidateVeterinarians(cache);
    }

    public static void InvalidateSpecializations(IMemoryCache cache)
    {
        cache.Remove(Specializations);
        InvalidateVeterinarians(cache);
    }

    public static void InvalidateVeterinarians(IMemoryCache cache)
    {
        cache.Remove(ActiveVeterinarians);
        cache.Remove(AllVeterinarians);
    }
}
