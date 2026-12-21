using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace NetMon.Infrastructure.Data;

/// <summary>
/// Şifreleme dönüştürücüleri modelin içine gömüldüğü için model, kullanılan şifreleyiciye göre ayrı önbelleğe alınır
/// (farklı anahtarlı iki DbContext örneği birbirinin dönüştürücüsünü kullanmasın).
/// </summary>
public class SecretModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) =>
        (context.GetType(), designTime, (context as NetMonDbContext)?.Protector);
}
