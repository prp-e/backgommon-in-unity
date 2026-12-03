using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class BackgammonGame : MonoBehaviour
{
    BackgammonRules board = new BackgammonRules();
    readonly List<int> dice = new List<int>();
