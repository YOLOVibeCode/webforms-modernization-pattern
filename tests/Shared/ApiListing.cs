using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Acme.Testing
{
    /// <summary>
    /// Describes an assembly's identity and public surface as plain text, one member per line, so
    /// that two builds of a library can be compared. Uses only names, so the same API gives the same
    /// text on .NET Framework and on modern .NET.
    /// </summary>
    internal static class ApiListing
    {
        private const BindingFlags Declared =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        public static string Describe(Assembly assembly)
        {
            List<string> lines = new List<string>();
            AssemblyName name = assembly.GetName();
            byte[] token = name.GetPublicKeyToken();

            lines.Add("assembly " + name.Name);
            lines.Add("  version " + name.Version);
            lines.Add("  culture " + (string.IsNullOrEmpty(name.CultureName) ? "neutral" : name.CultureName));
            lines.Add("  public key token " + (token == null || token.Length == 0 ? "(none)" : BitConverter.ToString(token)));
            lines.Add("  file version " + Value<AssemblyFileVersionAttribute>(assembly, a => a.Version));
            lines.Add("  informational version " + Value<AssemblyInformationalVersionAttribute>(assembly, a => a.InformationalVersion));
            lines.Add("  title " + Value<AssemblyTitleAttribute>(assembly, a => a.Title));
            lines.Add("  description " + Value<AssemblyDescriptionAttribute>(assembly, a => a.Description));
            lines.Add("  company " + Value<AssemblyCompanyAttribute>(assembly, a => a.Company));
            lines.Add("  product " + Value<AssemblyProductAttribute>(assembly, a => a.Product));
            lines.Add("  copyright " + Value<AssemblyCopyrightAttribute>(assembly, a => a.Copyright));
            lines.Add("  COM visible " + Value<ComVisibleAttribute>(assembly, a => a.Value.ToString()));
            lines.Add("  GUID " + Value<GuidAttribute>(assembly, a => a.Value));

            Type[] types = assembly.GetExportedTypes();
            lines.Add("  namespaces " + string.Join(", ", types.Select(t => t.Namespace).Distinct().OrderBy(n => n, StringComparer.Ordinal)));

            foreach (Type type in types.OrderBy(t => t.FullName, StringComparer.Ordinal))
            {
                lines.Add("");
                lines.Add(TypeHeader(type));
                foreach (string member in Members(type).OrderBy(m => m, StringComparer.Ordinal))
                    lines.Add("    " + member);
            }

            return string.Join("\n", lines) + "\n";
        }

        private static string Value<T>(Assembly assembly, Func<T, string> read) where T : Attribute
        {
            T attribute = (T)Attribute.GetCustomAttribute(assembly, typeof(T));
            return attribute == null ? "(none)" : read(attribute);
        }

        private static string TypeHeader(Type type)
        {
            string kind;
            if (type.IsEnum) kind = "enum";
            else if (type.IsInterface) kind = "interface";
            else if (type.IsValueType) kind = "struct";
            else if (typeof(Delegate).IsAssignableFrom(type)) kind = "delegate";
            else if (type.IsAbstract && type.IsSealed) kind = "static class";
            else if (type.IsAbstract) kind = "abstract class";
            else if (type.IsSealed) kind = "sealed class";
            else kind = "class";

            List<string> parents = new List<string>();
            if (type.IsClass && type.BaseType != null && type.BaseType != typeof(object) && !typeof(Delegate).IsAssignableFrom(type))
                parents.Add(Name(type.BaseType));
            parents.AddRange(type.GetInterfaces().Select(Name).OrderBy(n => n, StringComparer.Ordinal));

            return "public " + kind + " " + Name(type) + (parents.Count == 0 ? "" : " : " + string.Join(", ", parents));
        }

        private static IEnumerable<string> Members(Type type)
        {
            if (type.IsEnum)
            {
                foreach (FieldInfo value in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                    yield return value.Name + " = " + Convert.ToInt64(value.GetRawConstantValue());
                yield break;
            }

            foreach (ConstructorInfo constructor in type.GetConstructors(Declared))
            {
                if (Visible(constructor))
                    yield return Access(constructor) + (constructor.IsStatic ? " static" : "") + " constructor(" + Parameters(constructor) + ")";
            }

            foreach (FieldInfo field in type.GetFields(Declared))
            {
                if (!(field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly)) continue;
                string modifiers = field.IsLiteral ? " const" : (field.IsStatic ? " static" : "") + (field.IsInitOnly ? " readonly" : "");
                yield return (field.IsPublic ? "public" : "protected") + modifiers + " " + Name(field.FieldType) + " " + field.Name;
            }

            foreach (PropertyInfo property in type.GetProperties(Declared))
            {
                MethodInfo getter = property.GetGetMethod(true);
                MethodInfo setter = property.GetSetMethod(true);
                bool canGet = getter != null && Visible(getter);
                bool canSet = setter != null && Visible(setter);
                if (!canGet && !canSet) continue;
                MethodInfo first = canGet ? getter : setter;
                string index = property.GetIndexParameters().Length == 0 ? "" : "[" + Parameters(first, canGet ? int.MaxValue : property.GetIndexParameters().Length) + "]";
                yield return Access(first) + Modifiers(first) + " " + Name(property.PropertyType) + " " + property.Name + index
                    + " {" + (canGet ? " get;" : "") + (canSet ? " set;" : "") + " }";
            }

            foreach (EventInfo occasion in type.GetEvents(Declared))
            {
                MethodInfo add = occasion.GetAddMethod(true);
                if (add != null && Visible(add))
                    yield return Access(add) + Modifiers(add) + " event " + Name(occasion.EventHandlerType) + " " + occasion.Name;
            }

            foreach (MethodInfo method in type.GetMethods(Declared))
            {
                if (!Visible(method) || method.IsSpecialName) continue;
                string generics = method.IsGenericMethodDefinition
                    ? "<" + string.Join(", ", method.GetGenericArguments().Select(a => a.Name)) + ">"
                    : "";
                yield return Access(method) + Modifiers(method) + " " + Name(method.ReturnType) + " " + method.Name + generics + "(" + Parameters(method) + ")";
            }
        }

        private static bool Visible(MethodBase method)
        {
            return method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;
        }

        private static string Access(MethodBase method)
        {
            return method.IsPublic ? "public" : "protected";
        }

        private static string Modifiers(MethodInfo method)
        {
            if (method.IsStatic) return " static";
            if (method.DeclaringType != null && method.DeclaringType.IsInterface) return "";
            if (method.IsAbstract) return " abstract";
            if (method.IsVirtual && !method.IsFinal) return method.GetBaseDefinition() == method ? " virtual" : " override";
            return "";
        }

        private static string Parameters(MethodBase method, int take = int.MaxValue)
        {
            bool extension = method.IsDefined(typeof(ExtensionAttribute), false);
            ParameterInfo[] parameters = method.GetParameters();
            List<string> parts = new List<string>();
            for (int i = 0; i < parameters.Length && i < take; i++)
            {
                ParameterInfo parameter = parameters[i];
                string prefix = "";
                if (i == 0 && extension) prefix += "this ";
                if (parameter.IsDefined(typeof(ParamArrayAttribute), false)) prefix += "params ";
                if (parameter.ParameterType.IsByRef) prefix += parameter.IsOut ? "out " : "ref ";
                string suffix = parameter.HasDefaultValue ? " = " + (parameter.DefaultValue ?? "null") : "";
                parts.Add(prefix + Name(parameter.ParameterType) + " " + parameter.Name + suffix);
            }
            return string.Join(", ", parts);
        }

        private static string Name(Type type)
        {
            if (type.IsByRef) return Name(type.GetElementType());
            if (type.IsArray) return Name(type.GetElementType()) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
            if (type.IsPointer) return Name(type.GetElementType()) + "*";
            if (type.IsGenericParameter) return type.Name;

            if (type.IsGenericType)
            {
                string definition = type.GetGenericTypeDefinition().FullName;
                int tick = definition.IndexOf('`');
                if (tick >= 0) definition = definition.Substring(0, tick);
                return definition.Replace('+', '.') + "<" + string.Join(", ", type.GetGenericArguments().Select(Name)) + ">";
            }

            return (type.FullName ?? type.Name).Replace('+', '.');
        }
    }
}
