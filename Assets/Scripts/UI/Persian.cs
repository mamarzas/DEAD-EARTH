using System.Text;

namespace DeadEarth.UI
{
    // Contextual forms for the authored Persian strings on uGUI's legacy text renderer.
    public static class Persian
    {
        const string Letters = "اآبپتثجچحخدذرزژسشصضطظعغفقکگلمنوهیئءؤةيكد";
        static readonly int[] Forms = {0xFE8D,0xFE81,0xFE8F,0xFB56,0xFE95,0xFE99,0xFE9D,0xFB7A,0xFEA1,0xFEA5,0xFEA9,0xFEAB,0xFEAD,0xFEAF,0xFB8A,0xFEB1,0xFEB5,0xFEB9,0xFEBD,0xFEC1,0xFEC5,0xFEC9,0xFECD,0xFED1,0xFED5,0xFB8E,0xFB92,0xFEDD,0xFEE1,0xFEE5,0xFEED,0xFEE9,0xFBFC,0xFE89,0xFE80,0xFE85,0xFE93,0xFEF1,0xFED9,0xFEA9};
        static bool Link(char c) => Letters.IndexOf(c)>=0 && "اآدذرزژوءؤة".IndexOf(c)<0;

        public static string Display(string text)
        {
            if (string.IsNullOrEmpty(text) || !HasArabic(text)) return text;
            var output=new StringBuilder(text.Length);
            for (int i=text.Length-1;i>=0;i--)
            {
                char c=text[i];
                int code=Letters.IndexOf(c);
                if (code<0)
                {
                    int end=i;
                    if (char.IsDigit(c) || (c<128&&char.IsLetter(c)))
                        while (i>0 && (char.IsDigit(text[i-1]) || (text[i-1]<128 && char.IsLetter(text[i-1])))) i--;
                    output.Append(text,i,end-i+1);
                    continue;
                }
                bool prev=i>0 && Link(text[i-1]) && c!='ء';
                bool next=i+1<text.Length && Link(c) && Letters.IndexOf(text[i+1])>=0 && text[i+1]!='ء';
                output.Append((char)(Forms[code]+(next?2:0)+(prev?1:0)));
            }
            return output.ToString();
        }

        static bool HasArabic(string s) { foreach (char c in s) if (c>=0x600 && c<=0x6FF) return true; return false; }
    }
}