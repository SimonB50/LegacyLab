using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

#if SERVER_LE_5 && SERVER_LE_7
using System.Threading;
#else
using System.Threading.Tasks;
#endif

namespace LegacyLab.API.Features.Pools;

public interface IPool<T> where T : class
{
    T Rent();

    void Return(T obj);
}
