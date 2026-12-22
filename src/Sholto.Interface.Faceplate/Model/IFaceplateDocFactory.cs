namespace Sholto.Interface.Faceplate.Model;

public interface IFaceplateDocFactory
{
    FaceplateDoc Create(string json, string source);
}
