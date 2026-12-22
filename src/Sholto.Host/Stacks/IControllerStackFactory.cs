using Sholto.Interface.Controller.Mappings;

namespace Sholto.Host.Stacks;

/// <summary>Builds the <see cref="ControllerStack"/>.</summary>
public interface IControllerStackFactory
{
    ControllerStack Build(ControllerMappingsOptions options);
}
