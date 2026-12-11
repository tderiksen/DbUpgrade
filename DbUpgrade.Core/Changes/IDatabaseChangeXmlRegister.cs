using DbUpgrade.Core;

public interface IDatabaseChangeXmlRegister
{
    static abstract void Register(ChangeRegistry registry);
}