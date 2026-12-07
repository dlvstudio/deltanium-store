namespace DeltaniumStore.Security
{
    /// <summary>
    /// Pinned ML-DSA-87 public keys of the system keys, per network (see SystemPq). Derived from each key's secp256k1
    /// private key; public, like the ECDSA keys in GET /api/explorer/keys. Central's appear there as centralDsa once
    /// Central runs SystemPq; null means "not pinned yet" (then nothing can need its ML-DSA half).
    /// </summary>
    public static class SystemKeys
    {
        public static string? CentralDsa(bool testnet) => testnet ? TestnetCentral : MainnetCentral;
        public static string? SuperAdminDsa(bool testnet) => testnet ? TestnetSuperAdmin : MainnetSuperAdmin;

        // Central 025a49d6…c802 (deltanium-test), sha256 a89597306b5f055fc7e95feafe0555ce12045c55a5ae0cff90cdf43e2d605459
        private const string TestnetCentral =
            "lOcDS23WkUm3bNBdv5i7/YtG9RH8JRT3ybGLi8fDksrUF9RI9mJ6C/ADU4QL6n27X9gtiEyHLYciWoOPt011wUQ0pp2dI6O5" +
            "VOc0tS2S1sZw2mX9iP9KfVfliW3DGiLpAbDBIfg6WbVdgZQK/5zSkXc3PgbG0PjHJbdmjUPHKO03mDz2NbJEiWAjBx4vfvOf" +
            "eqx6N8U4nlF8G+p0coEZPYE4Hi8JbVTaL+0WiX/DG8GUJcp1kQekfC63d9Luo7R79sDRmGUCFDJaN662tms3drl+JVHrVfXH" +
            "Ds4cusOgevvHpz/KNe/zOj9XVDyTRSk31B8/hkHd8+pJn/Rw+tAFCcsFvDC9gme0uKJA4UhZ9RGsERNLkjEEhOm1rAoT+JcX" +
            "mEt6oQSJq5jOGgbDMX0S3hBrWb9CfSA8ZXADRQfjRwSE8hTRq7G99e2zThOSn+mvBYJaZJnydWfr3XRb43Gr+kEgkHeHaHI7" +
            "ssRz6Vk/bSg78SHmb7iNfUANqWcaf10PWy9nUKnu4bT1hT2rRlfAkYMS1kq8PyX7QiY4wrSAUectN4HsVpZlTq77za3UbW6b" +
            "YkgL0KC8kpc5HXHwBFQ2fuzHax9MMIi3HbTcpOOT8GMS7+nLWluy34vjIVQ/GZkqQ3Aq5ejxEuJsYau+JuWZa0k0rotvkpoN" +
            "cGACvQuS97d3tj5rqv7uJq9Arb3UYJKyA7rZ480Shp2cTUmEyOcLVdG/lnSWYOJdGE2r+sU1BsSGqQ/gY/VpwRliZ2dNVNjX" +
            "xlT4x8loVqXNVPY/pXbt5BAub/PndAH3w9lJy0hLu5LJkzn/kgQfI9w96ihrpbD/xYuClQueSxlJilX53aiOkEWoTiNDZvv5" +
            "Z1zl1f1/RV5eYGNznWfAzqoHV4uzJLZke7z83jujoSuJTDf6O/2mSe1RWZq/xoGVozUMhXQhAeUohSMg0fYtfHJOtF31Q0Ot" +
            "N43VV8sCr1JlCX5UUroFcfCN6SyBkpP1BwdAWyxldqKEfwC1bikKsVXmLW/vdIwVeY5k+JG78AFt4Yv+S/gvhn1yZkXJjUhT" +
            "csHSqCUrCeXXl/Mkx9buxUdw1cWywbS+8cQTA+Y33UtQ2F6jHBWTLmeqzAcoNKA1C5PdD4VbGC62Kzd8bLQyGPNKCNfLxYzj" +
            "HCTxaC2UO2lDCOUw4QJ/d6yYcOQnpqSFRr4tVocn77j6LaCKl4Kn1u5FfC/dj+Tq89Plo4tMi4glms463Jc0ENG4rCOs79S4" +
            "+R8rOoWWgjOY1ArDITF3ypqib2ZvT/y45E4+MP6ApIjLl2clyNqoCj0L/6RhytATbE6nZXYYZzw0XPcv7vGtGYrV3Gg40Fc7" +
            "UuC2I5kJr3YGhsT1pVva9rnSKMRHz4zbWAjb8fQHWVfrFqsPF076E3lqR6a69AbFyomoPbTDSlgmmOMjM09lqvhAqyg70mUD" +
            "E881r91YE2XkN/jogfR6OMAf+UHQ42U86sydeO3eUSC+1SJ9LzaUCckgU/Mr7Qg1CXHPOGu8cleEKB1q6YrTHja6BphHZHPu" +
            "lQJ+ftinSkhyJZWwzviOMxsbGDi7Sih+hExmGzOVlBQHpRq+UBtnUNUCX4v+98jhhuXaoD41cRUAdH9PO0T5WMaeEza4vwju" +
            "1PSlf5gmzXKkPOwsTZbtx2Gr8WTp5YJxHDIIjB9P2OATLQxzLw+bcbN4jhD38hywADa1zfJZY9X9b00VBt+F+/oW/OW636OO" +
            "Z/B70C4P7E2m7/kJahnSdWYxLMZMs5f6brH2XJv8IdZkInjTIgLF+agcdPJi/gRNas6haF+wcCyobE121vXcs8QxvEvaA060" +
            "wcJ/GF+qNBrkUu69JH4iNfESXzZQnoyTUPSpxSjvoq9FiOUtwbBNoZVjQz+OwWZkZ9nCTlZp5SwuDotlrLJGJIgsj/1FFObO" +
            "ZcxQU/rvRzAwBmEMhK8oOV5b5j2YU+prKZ4xpIOWKGhPIqQPeTgJBDbHIl+HrCy8JmZNqakF+qhv3ca1F8D+eOw9fgS9jdBP" +
            "5akpxZqAEQHTg7/XSyCgREItVZU/uPFl8XdUJGfOFU1UXad0pLHXaYtLJ7NNlKgkZIFSd7anHYboTqzVeOctPNcpPketO+yM" +
            "R9ghVWL+5F3YvhVS6LQMnXTZxnuZukz8gjsx19rzdN9jCfcX9s2LsEkNfeKjMtTCmo0oB3SkxTMP3SZnDV1zgIADZZ05AkQN" +
            "YNhfocfGZVk4oLyOfMHza1523FJKzE64ky8iSzt34lDIO/cWOBgN91PlGhqIZ1uHar/darPY+nRWlQWpnTFk80GHE2uFW3u6" +
            "YCgSZ2Ios2k+4P6E1regnRJHj6s4S5DKZE2hdXlbrN2VDKjc2aN7a25AWMwrPwE6gI/77am3akrngFOU9dPCWLdQZZTQXEd4" +
            "KmDWdFTZ0HZvpfJURYq8IfHdFg00JcJQS6HzZRTmOYRjnFyTcqieLcnMCgG2R6/pzA+bgQqWgTLhQi4FMsa7/gDsx+xEXEkg" +
            "THirlgpDyEpzbva64rfTcpTir9P6N2l0LUmcyVXhuqhbtmwjHatG7XRtJi16M1yNvJ4OyF04lJYu3nyIoaBKNRDjpko0zoAP" +
            "yNi4nibRdKR1CFbyVllnqSEQ3Ahcz8vtO3VBwnZLjPgEWN5v5QklxKpa/6K17MdbeVdkUkPS7j7bPnQq57Ukv7F8Abd+SD7g" +
            "WuodYFevAcAU89D9WcipJjuvyqC0mpswrxkOPxookKKZWQ4IVbupBAF/GIL5oMz4WR8m0sbMIeKmC9Ifwpsmfd3vo4ReQV3T" +
            "qTc+50FkR3+lBXcR85rw/Dyb0hYNCXAwbBGMSHUTU6uH83P5hWknxzwsFYaNy7G2a9R77xUoN1QyjX+Sh3LwXpt+WUzPP3/R" +
            "agPSDk9imXs/RIL/iK0qRdG7DClgxo95F4J7TjLJY0k9cvfny+obiAo1TptWCWzumbv/v4ABjDNWAL4k7t77p2mxT1Mj0m2J" +
            "lJIPVyGgtGOmNNxQeY4lcgfmOj8+fAn9hhJq5tdZ79oRu9BOvNrC8j9jlqSE0v7yqsfwEoSY3JD5RW31NYISELSAzF2UdHJX" +
            "OLR2QlCvAE53phuPJufUXwS1mEXKyuq4LDSHFUbe3NTKo9/GX+0ZlxcmlmChpWwyC00Qxt5sF2O8w1hfPKWGfGDE5TZcm10O" +
            "XvaPTc3gMwUXFTvu16ZlWuKvRyvcpgN04Q5hxZW09pLsSTmCI1EAzkW6gpq5x1SHTfmbcJ/OsRL5wu+HbYtM7NcZFfHPR1h/" +
            "GCueXNzmbMZNvY8u133lGzbgr/YKuizW6MT1YrA7OBKR1qIqz6b+tmeupamkSNf/ERAECwgXFOdlUybZZVGVIwb4qFM7v9FA" +
            "6AgxEH0ka/5anjizyA/907aHJWRxHX/Fr/AzNVRX45n70vlcsiPTFqlXghXS2O0rrioJXNh+CkY7ze5dgKdPgf95f/41Wk8U";
        // Central 03903296…9191 (mainnet), sha256 e38c585c5ce0047ea5f0c2e57cba912cf7a06a760beeddf0383b5e4d7ede1da8
        private const string MainnetCentral =
            "uzl99iJygAMSdRszEaGpfQ+fl6PX7/eUL3fQ1xTBcoBvqD7zz7xi/U87oO7wKwKuG1SyHH3eA74xdWQtPx/7cOHNSWao9rGa" +
            "qYNsme1l7ZZFVn5ZQpHcLV20RloEnc8d0a8Y71dzK5+So3l8lIc1OkmgXpaRW7FudusjIrmr+7m2cdeHHTT4mtCGb+nMJtb6" +
            "9pcDA1GHbBGX4N7x2vOz9lbRQouapo7S3ASt7qNRCjtQNWg+35Vev7bh6pD6SQIpRzthmdNr/4f0hOxuSHkaaoIQtwEHzYJN" +
            "WCTrXeN9sTOEqz/NMs+iYl4toPeT6ixH9u+FKX/PcoNnSb/jDe8XbSojlLi4vYp5l/uKFjc47E6xUc9zz4awLJ+3/s7YfY1G" +
            "p/FbDxHEdyKDSm64WY61TAf2ChwP7rtzqRWnCkttpf+aiFFSWmBLSdr7hvxXkNZLpJttdtBAzUaXcBq+AcKULDq5UCiCOMcv" +
            "1Nt57HqDUae77Sfy5LJnpFsG/yJo2T9B+Hg5omxO4u5hLdRL5iOU9PIbnNWfknz6dCj6XsmFMqkrZj1M+izM3eJJOSgnh0xV" +
            "Q6wliuChYYQiOEWSnVcA1gKVHGRLOxJ2hcPwf0Vj8SNaYs6q/hzAzejbSxabSq8r2Thf4tCxTMMqUijITvAAXHSOHkU1eu77" +
            "tO4083FChHSqBKb/AO0AxyCovOG1s8fmB5w3LH1R9dCXpifmnHufMJRsjYy5cw7nM2KCwLva3sRNsZlvyWQa+bgsKeYraLL4" +
            "jJ65ex7tCbNAzmmsJtpO2Lv6LWj/9L3YrHBlIj49+4vrU6p92HfrITxy+qzqcgug3uEl5KewVYR5KV4cwskCTiXEk55rhZMV" +
            "C6FtGB+J/SZvrHca/QDje/dKRz42gb9lClPQQmEPBbPX13yLSvGjRuUVpMjWRU/pjJT+NN73nLkNJ11BV1ygvMn1remNwI5h" +
            "TBfigDq4lU6uuEw5ltA2cmr+4Y0U8wN886i/vqOSbdJjVIg8sQOGussCBlclru9LEBXlMEeC3Tk6Vbvknn9hMahMvk30gtWq" +
            "1nyqGOANoBN9Yg9TxekoeT5VKf69iEnbBE2GeQ2buzsq297zEhheRlTKchAkTiudV3A5IvzjECZlTK2HuG86gzbG2WNv9pNp" +
            "8LcCx+COgUDa/6M9TUTlGG7zE5yIwqqXDcI7CHCbubJQWBK4tMx/hpuepWXj8dIJ/FH4Elt53L910cXYLj0uZ/molnL0HxbP" +
            "hy5G5jSTDE/iHWnWoOjqGp/tZTsp0oMZdBCQsdUlVb5rt2NOm2fBOSdlG6K6KD5WYz+SL6w61Wxc6N58xRG918vQekp7ddic" +
            "mYVzbxe1IDVpHiPnJXGIP5JyRCQOs/Tn6DW1vfghsdRC6P3rmEcGnX/KfTL7Fn0mPrlvVY16qT9uckpF9YsTvE304MXswqk3" +
            "b4IaqBvYQ593bXloj9IBEsv4yDf45VmMovlxqNC+9vQTUx8Oh4rtSIKFL9rGR+l2M/Da5Iv/k0+PoqQD7Sh4/4XHSo6ZJZpB" +
            "XaMEo+GwgxoiMmCi+NeXRPzW9+O4SYVQMnL3aeFc0IkRzC+S/PmrrYzfSQM60bO4lg6X+LYD0s6nTgpworPztkFdP3iruvOX" +
            "H9zGfgC6VG6oqyIIR5A+HgSLkWrY78pnjhK2IkgvgnOUO6GTC5XMYZohWCpwMnU5cx8p7z+eedyDYSbFjDtU+4BkHWDSEXWu" +
            "QT2H36UDd5KaO5ZzwAXJepOFQa+0QiMzXF2qRdgrQbKKUibp2UzqW9nSMyb4EvkOSvWq7fiiAqgFVZBwB5Q8Q+8a7vCxHt5T" +
            "2UlaFzzXmtzTMLo0yTDIaD4QfziQMBMzkzqg/lvK/zqYDIJBRL5g/N+UxjGlN6LGbWok2iiHx/YuFbHdb9FO0i4jtKBub+/F" +
            "dsBjDPyhJnNmSAYSz6SV3+pbqXQ59gXY8g8xiGkPty0X3zWpicga+U8IjMETrtg3Gqgww3oJ0EnfKr7yQcWs7ynvJPH1Ik7/" +
            "z1qkHEZpdW4mhuEAEw2rmO9O8i3fKtbXwL/59lOKYVzB6BOfvfaauNrtsGl1O6nMswYwiZMmQgSV/Pn40vCEvvizqIyhWfUG" +
            "Kmvh790e+gcf72M/uy2AhmIODeuuLgOQv4SlebtWCtw6mvsBIrh/Y2vUUwMad5RneKkq+jVLiyyy6Cj8iN4tvwGoIo53ofra" +
            "2kBXAV5RxzufwsDy0Z/9Ef3g5TmfJ54lELJ0HiWK0qyN86L/cdDkAVLIJk4USHNslNl98mLgCRmSTYifGX/1a80Tl8R7+8is" +
            "FNLIACn84r4KVvqh92ZJCAB0fs5XNeCvPQiLY0ygZ7XOH3z+OVBHZWez3aD5evaIMcqZFRcXPRRg+9hzH+xoFp/uMZcqhlJR" +
            "lilaYXKXQ7eBsVrOr8ML7l+n4STnR3mGN9pb6IqHZEDYwV/2sTHk0b9A3J1EntNYHc3kOYwYOXyT5qQKXUQfSkxKk7yQb2Sg" +
            "L1OkPVTtROVVPOqa+bp50eokN57vhKmFoku9KJ3Fwf+HVMrMbxNZpojFAx9J8yIXt29XbOFaCpLpjkVvDBtX9F+ASPr9AuY/" +
            "+Pr3VLyZemyrXtGU+NtUVKoAq1xRB1KHZCftdgknqQIwxL17h+pPvEQt0fMHyTggbIKngueIIQcYgUm1uwTGRycUF/8rSAkZ" +
            "o9YHHS6bf+gzugeOXeaHyXe5xfIyJSz6eLDcEHvFUK57avWxCatgsjgTRZc27jbNI2ZMqjsH7MoYL52m8BiQZuTDQ5O2dEFU" +
            "91vzQxTApN9jLTdcKMG7BRpLbP/c1+dJaVrhYOKz4XBmoWGzU+qz+kmVArsXiTI3slYLxkdXyDTY99yvJcX3iS4a4EGW/ynv" +
            "0tL+2urqWJu7b568B5eCGQ3sdqXrFPlDvRpuyiL51ktFbJzsdgn7/BuPKAMUkeRnwIrX0ZuAXU/Tu/p8V+3VyDeImrP3LhHN" +
            "4XoakZ/QLNNpQjDclIFbuh1cdltJ3kE0kVVGDUEit2prG2IJpTyZurcIx8k6MO6Zg0IpHQfEPHV9Hbx2nQ339KOFbT2bFyys" +
            "h8May26Fb4y262mBPAIsn/R3jSq/7zzcZFDUcQMU8sSlsvIT3QHdaM7sTPOZCBB0DxaWmEArKvLYSGQXagMoErrHcaTtWnCn" +
            "mUdbpjoD1RS0TT7v8mW7+t+enQXeHzPuTURmu2DiMbc/J1ftr9bKTHSnAISwZycadvgsCG/bEoJpwFikolqZWKT1Ss3bv2VN" +
            "wS8u/QvA6xwJ/2nMYWnFnmQ8Yv1KQvUrlCeWZWb+zGpjpazuvecxWr4TXlKXaxSEvJV7wwPWLLTiJr5xp7uqrW1l+7RtGO8t" +
            "es1inpjK68uksm60vw66w957MzL33f9s8q3H+pHHvx79jPF57i0tej6hkZmcGOT7BYHPkUBtKqJSNVFfgHqLtnOmxxG8eL9u";

        // Super Admin 02dced09…6780 (deltanium-test), sha256 ed26bca45c23d1bfe81d426288443ada1e3218ec316ad6b706ae4f478316854e
        private const string TestnetSuperAdmin =
            "8hB9Vy8MYOadEwMrgQsCGd0lYi6wIhPI1OsAg6kYy78dxg/kvRHHgEsb57y/C+z+cNo1hmLfeLUSEBtIoA6uzPyHuJkz/K6Z" +
            "iqJtGFNX1KPKyNVeh9aZ0mY7ojjxeg/TV6ZW+XV/beBuHWriwgFWv1fNzjBCHPU5joUS7xqvhuE1OJ2ki+2mWeKVTPVm0y1H" +
            "tkAaIdh9qUUhQ1D3MCz1yhrKa6EaMAOwTYLY/rhfHtim1qqFU2ehqC4+C2PyQWrAjKtp79fhWgFjCgfMRoEC8CrnTD89DyEj" +
            "Q/YZM4GgtsIeDag6EyJjvAS3SB8i7z5ayyZbO/Chj9cdGEiKrITiNkIcvMmCKsUyE2lfuEIGQAwuytmjNG7WD0fJ+N2uEw+k" +
            "4bokmnvRHrO6zK5lhMn82w1axZNki0nFIFhCJfI4ib2dFD6srfaywwT9mbHAu0akebIxm1ZHc5BnMTuNuAqls7LxPyyknzqM" +
            "r2ALdsWOvCulwmejcclPcVV90ljyujfVqztxQ8sC3mgkqY9M1mlCfIaRNOe8Uyb0bjfwH0xOojlgGNUkkjeq2MtojieY5qM8" +
            "ljV4+APqdTqUAb5vOTmiO7saYXJ0EG1mhoq0f54fjTCwU/z0KnshyQcOkT+k6wkZG9GLBVkeG8le7LRNHN41GBg1yJfM+cmX" +
            "W22i7oVo/ln9+UWDnislKz/nFAklCd3jGBKY8zmm+fLkVyACe9RKlOyg5cEfiiMwZtzur9UoHinyLJd2o1qEF+sQA4D11QTj" +
            "Yd1MU/URn8yNHCIgIRAhBd6uNyCg5nraBnyn2kfsOW8lyAeg1Ts3cqi3JUt8jqt/XmqrePWUU8S79PdWS826P+Q7eKj0vF3V" +
            "2ObwHHOI8YW257CkZqp2rRkU2RGPEeTqzUmTVm7B/bWSommkm+tg71s/67S+6pnXHW4nq33V7muYW86TWSULx0AmetaNezAJ" +
            "tv1E3la/Z332bGEBYLOEdim8KRK0NVvwD1DeghEGS8WMhnHyz1gFM3icfe9DQJq4dIFDL1Vr2BcXApai9M3zYkkt99Qqh94f" +
            "BhfXIEseWsW92MLrGIMSKnZXsjahqE+yJ/ZQiGzIEecd4sY3Q0EEvaPJncXWRvxxu1Iup5ehMOo9zghvFEkYeMPb+TWuf8Kn" +
            "sCLZDN6yD2PzDlhuQ/tSLubEvRThmz6v94VnwzH/FMpLNwBRqA9E1+ka9vJEw2s1g4g+BA0sjBfUC4ULKHAdejsXA38lRN+A" +
            "OBtkHAVPJMetFfCdMB4TQA1SjMYbhy2e9STmzY0Xy47lPVUmbjV/4RONBs4k95mG5cIL9FnsP30dVghmFnftjY5Lr9O7GOuV" +
            "nqpl05SNQHLWM/7r3Kck6lXKlEImjFbD8qXpP+EB3kirqBSIQPjON465Vh7tmrQA/Wypi2VmS6IhdjwZ0ElekqCVIujxQO+A" +
            "MoaXveRyllc4tScqmUik3Gd95sQcEZxHIWO0QKjBajILVOE9xF1s8v9Mnpg9doOS3bSgX5dM6bPAhuO1P8kGTngvWSDYl+aB" +
            "pa1oi3cHo8NPoDGlyOdh3m5dezrzECaEU+eBgLC1CUQdqqfUG5I8CP7pXD8Y9URacBlKAku8AEYi+TlGyKewZ6KHA/IUwYBa" +
            "rSBAvpUyKFNooKO41Dz23ij+ExA1xHvV3PravCJrMFJ2vmRPG2yX/VLduR8VgprbhRs0iAsAgxrlPo//NQinxDKtLxE4R5w9" +
            "Y7PULU65xc76KDgjEeUjJQz5rbQ+M17SRkZFwS2+4d+2nXgIJeUCbuKrBpiVDZ813saEoesXuiLzhTiHGpoZF39XHtlho0YG" +
            "5K66Ft4E7oH1wueflAyXu2xV27b9UMnwBq+673hRCCEZ1UaCebP2D7mQOHpMiT7hIt2HkHdVLvZtl7nYk7c3DtP30RRae/YQ" +
            "8LGOXzcdhwGPV9QLql+uft4DGP5eg8v0mTpaLjtgHJ5OUwGGMdGV44/FMuBSKKFl+Yt3Z4lAM2lJP4ucUw1sw/jsJRohBMTI" +
            "faem8QsZh8NWUiZhAAeDsukU2wwqMCJqV4SAL5Gc0MJA6rXIGelZdcaowOVoGV4Z+X32ngA4eQhf8iwRqvjQT6TrlofqINjH" +
            "TnQnswt2LmtAsbqlx8QufdORbALeEW3EgbGSThQZQjL1faJ7IiJnZOFr+lurDZgvFHi9Cs1TfvtTlWmlfzgWeyD5mPt9+m7X" +
            "AZdQTk/v6RElJdxht76cEhJvspKyE+so2/LGHf4APSorJU/qZEroxcfx2U6Sa+y2C9EAzQDFJJ4SJ0L/w0iYT6zHOoKWVwKk" +
            "Em+REUFzLZCd+JnCAJTvYS4soX4SMB5KCNMTNvOk/pQ43o2lDxbCNE5fv7a8vRWZ180R8Y7Pb/GhDwd4am7ICtighzcFEHGr" +
            "vxN1WedmtBobkJXHwB4ebu/XmHF+DqdzAMmdG07HIAKhCQRyJXzHEJ6r2JZQXWwCDhsXpJrQmExdpgHBQ5u7Y+RjulDOzln/" +
            "URI+tHJPpwjMLhHJzk8Rxw4T/Ii1xJ8h+IDzFlfw3ksvb5UX+Ey+s8kdKP3ggVZQBWp3M82wCUTrTWqNE1qoBdonfZ/PmMVM" +
            "lsGnyZnjWe2f/kefdPlYci8g0+1r9Jb6pYJjApxpbxddgAyL4g6XLCwZPVQ3BrEqMQUKCtGIb7lcmvpcdvR5a2HnPUaKhmr3" +
            "+15wFcuFOH+RWpIakUxWxVmaSe+xGujB2Gy3nEF8K/8zIejm+hqY8P5jnb60QqNgbVwHOnwpM9OO7ZqpdhvTb0dr7f4JitoJ" +
            "XLPfALcPym09L93CUjuOQAcCzlHXTKEKXn6Vlgkh26+8sjHF8fLA7/pT+y0Al66tmal7Dp99B9v9ed2KTVT6sDEqA8zucxcM" +
            "ikCOXw85hxbSLAIWLJ7ihfu4cfmG244NQ9PD2MRNh7xUesXGTf6wgqIqEI64LWwLv2jQZ5D4uHv4MNQpM4m0jhUszTzbX1qc" +
            "UxZbEFjwsfFQg5p/DXN3lxdqZfCGAR8c9OQU/F5HsbWAbEuu47VU9Y50IGn5ntc3ukbhk1lGBqIwM+jAzCctFUiieO7WzJ+u" +
            "5zb6N9PLDl/lNSWar46esie9E6eNslXvtmov/1fgRujiYGfywfRMOGzt1Ow2z15d35U/JLy2sMSSzu0CNCzpAQ3TD2VVmsha" +
            "tCs29FEkNSTomSa5f+fRf3wKqK9KpTRRBQqTSOrA9zH1ljJ/wrFocQUUB53pSfBDBGhaMO6/TwUO7sGNcZH0qfyTGPOJhPBG" +
            "K0dgdlWKYD6lRlFJ1b9XQcvEW1ALDd+ZXJ+smQKZpiOryc2JgPS14wqxys6jaPLfYRboDZJU8hE1+sg4UcP6rn30whYKhten" +
            "tfz4q8TKuj39nksbOnkKjm1oz5BQDAMXRic8JnVYmQjURdzPA0JJOZFnnaWQufjPpvKfvldh99TA/SrETDrJ9FaTztm+fukm";

        // Super Admin 021fd57c…65f7 (mainnet), sha256 350f0f56979b15c6b84013bfc1585b8ca864b3aa3eb1ac36e39dd9c42a1b7fe2
        private const string MainnetSuperAdmin =
            "vS1WaVABD8xfcxoFXDESwXxWuPQQ1FqsJEhz2L+RFDmTcFGzTTv2zzN/VnC7Rul2YvxkV06Tlb+8RjWFo7WNeQ9lAUn1fsvo" +
            "FlSMvfsLICx9vCOJtXjboyrr0MD9QIK9JzL36jvBcFnto2P8ENFp9D7qIs9975CggrsVhH/Wkc6jlW0tcm9ccU7oeRL4j1FC" +
            "dQTUSZnBP2G/S+ROYCVicQqsecs8mVJknRjqaktbyr5m0cybLCFK6i0b9MTAyAXjxNo3lfbILpUI8FaeyOvf4Q14xy03yXAP" +
            "3l4OfiMlCXvTHN+pZda/+1s6lV0tA9BlADRkyh07wxdxnmZvF2HalTiTN6XtU0FDSpYdv9hvF609ZJmSXCSAjgV1oU7AfJwl" +
            "Pi4L/vdBh+/KZSjuVOqYxk+zVD9aqOwDcLuODlZI7rd8sYXZVZBx9isPW9A2goysANXv5VCHkpNv5qGRJ+qQjHsg8Dd22vq3" +
            "S/4dFdSiT1qtyszzaOwx4O4tCUsiOaHIxoBpGgRJ0jSSaW0KFVwzxHhtCg7eAbEJF6W0Ed3vcHYSXHauTMlPfMO9OWdZ0Z9Z" +
            "Oi+9bV6+dKf1xXrVgghSqrtzw6KVU7Vt+JxpWmm1fLgpkogttzC2vLJgz0UaUWkUlptNlKw+XQ098SQnyXH/zhoRz3QEO3Gk" +
            "K+KAXPNDWoZCwlTOJO8uLvzX90vFz2rdrZHj1IhBoUtAs0xiRJ8U3EZCjKKshQdMI9c/655O4X4m5aQUYwzF9asqXsmGqH67" +
            "jF1hXCtJDXfhDCPi1cD2XiNCD3SpS26s78P4PWs0QE64xdhzkVFP8HRkdAxjDBx0ruXrNXechQtdXAfjHe0UwpAADX1iRBDH" +
            "rRojqySzU1Q9HuUy9ScusBjHZXtPji+IeaUs5/jvXSXfBaGBCaa7tNGaqlOg49mMYTbw5JDOiE5o5iv0Q2ZrX7TERDFBp2ys" +
            "7N8bfD24Qf21HbZo7tKHrvMYH93Qa3g7PnJ1wvRqSlRKMFy3Bav0TdBZ0ocko3iZjBH2MJNXtAA/dnbYI62yXn5yEKEsLyjv" +
            "39JgiI0feDmKP3eD3IoA19mmruqsJbzBTNSazrZgAgaDM0GSJrxkqLcNcwz8nQny4vCYy/g54LUHHUwbZUoQns+rLeCiEllG" +
            "a+mOQMH7tRLYVTo/pRIqzI7EbGXaXXgEOPZd9e/ufcPvP1EIt+kt3H4+0D+nqAtsgSIF8T3PaxnvxB2Tx3SoPtywi9LcXhaD" +
            "qv4T2iCLlHb9l7HcSsh3Be8hqS0Jtd7akISGakWTzC69OCTsTjNYz/zUQSMRP5snaEHy8iV46VVMSiPfk1mtWU+x0zo5BpOL" +
            "OGhnOezi5sH1XozXRBwrrixINZ/jkmcK5nysM/VWGvUE+XVvghwAd0LNpVClC78wpHOCL17q0KIrLJhyhYOcgPqfz3174Sdo" +
            "dszU2iWir0W0KV5oyCtUIvJ12QS3+iXRz94/QSJ6K7YaTTitveXKZYRtSR32w4Rez6PqjBPaLj+VjhnVnZms6+W9seCBKqQF" +
            "2V8lECxbl8WNsJjG6OYZu0+4aM3J0Zjm1losmxDj8D6cjMobFILCBoW/thmHfiNtI29NA+7m9CmEim8e0FWkvMgOoE82ze6k" +
            "q09aldNbVXoFbc7iTecmkBwNPBVvBMvcjpZwuxpaDplOjDIW6b3X0phBFnKAwXMy376g7WwuP313OXNAcHtlqnWu+FhxO/uO" +
            "gtTF2XKGshfuo5niFBUDg5Jqt4RFwpMNzOGLk5MZCxvWW9JncRBXJP+3a9Gnrcsd2Fn+l3G2QdjOE/BR3ZL1NtPH5uCxqu6P" +
            "ElgCKlZmADCH5qGEkjiSfJkuB67fyeV6QwCUiaVSEKGXOIcpc0lF9cSYYjXUXb8N+nymSsthOvl9qCj/InkLkB2c8YGIeu/a" +
            "UB1/suWZRF11Y/AlIEtpyFlAn42ADcq0GZlxSKnzxiE90oW9iEG5uMb/09Wxp9aQBJz14Vh5s9ym7CsY7dXNxVoAn4As9FC+" +
            "FyqfTZCh+Jrk0KyTYZzt1iuuotoHbLvYtcq7i3l1538NospC4Q6we92XR/uKGtN1RzgVsLiAxIOV9MHZWqmXMzGZsDgRFWyO" +
            "tA286Zwckepzyv3kOrUkxq/fVLgQCSD/iWZ2q2CJAA50zTFTmQzBOfDuoWNloWGFKa75eOTcSOyLpB6E5z5bAeqmJ7whk5Ex" +
            "pVzFmr7+AtCN1clI8Io1ObA5lkqiGd6uMeCdTshIXoAbLMHpyC33MEzfQ5n5Jogzi7c40lcsDVmFOvbZMiJAe1itu70mfSuE" +
            "JoM7IxNBHZzsNW6e8qAHS92XJQHEOJdx+KCaqQ55+ceEG/+C6aSvlExNPLEtkTZuhrNtPWYfKI0osXOipe1AN3RaOOaWxa48" +
            "TcCRuQuJHttU2W2/wnAUpfrxUBOLlwnIZErlclIdG+y+PtwGndlnPTRfoPbPQW3r1/iXbqcZEEtTc8iCeXHx1dYbjy4MTXzi" +
            "s+vH4lY5lyFUIIIwAbvMqDyztfl10eDQzG8MRApzuWArVLrKO6h/wA2+/yJbA/4yIJsCsURJdijl1SF75Dby2bY7MoKV/KRz" +
            "y9TTB446ISZNHm66EFCkMBPvwLcLCWH+mudRPpSgN+wcXYRDNwmzJW1a7NXpvcFSj7dbyfL6MOGagFmkAcK/vhcAGCmWcpiG" +
            "f9jxB4oFw+vsbTIKPUVmI48GOcIsxtwr6YIyg96PBvg0T83M8Z3bcNI/HMIeCq9lR2i88n/O+cmVNjlsbEAFneFN0N1OdtP5" +
            "d1eZV57lqjGAWPB/QpfZESKTGNsSYcmAwco/OAqv54/edfCHk0cWTeHKgy976IL6nG6YiTUZ/Bc04D7HgfJUhDkzkbG1/k7K" +
            "m8zzp7reSKm6RP5m29nP9NNF9laBmy2xNmbIzr29T1KdKUt2tLOQBiO2xj/SH3/Ulxth/zFSiYemCLvgqZG8jOq8kCx7kE+c" +
            "GDUvmknbkKYrbukbJx4hRwbnNijtB9j9y/HkSOIJg6LX8uNqt2YOKJbohUTwSeCOSphjkuZYY9RkmBEXWNmw98YFWcag+gyA" +
            "GoXx5uNLyJqAsxlhDkjb9JWMrHU+YBh+gUxJcr60ZzvdYhqy4F+L31dxrnyceMTtcZB7UxJb5lBeuSnZFeKYYsBJ/Awx9NNu" +
            "qo1ry9nFMG+Yk3zTWhCsdNKgQUY+oz1dEtsOiRc9xIUg4eKP0VR+TlUPzEvwoUc/flZlZyW08IEwonlV1b+lOd904EPZcMDW" +
            "j2s+T+F5nBQNyXr990ApR89r8QhIuaiTomJtrLCzdUH2fa7KPug4HmgZZI3ToipgiiFpFwSnLw0zY2LKCe/IOviZPQassJFe" +
            "gdEizJfRbdWfO9A8bvhTWrJeqTdzWf545HQFZaZDouu3lX57OtuJXaUWXxvx5cKk/FHjbNTjffTIIxm6isiep0FKzJdCTgJn";
    }
}
