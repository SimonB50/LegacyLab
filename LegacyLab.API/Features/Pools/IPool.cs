using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegacyLab.API.Features.Pools;

public interface IPool<T> where T : class
{
    T Rent();

    void Return(T obj);
}
