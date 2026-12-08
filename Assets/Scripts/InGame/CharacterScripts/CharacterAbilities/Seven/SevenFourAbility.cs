using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class SevenFourAbility : Ability
{

    //this means it uses base on trigger stay 2d damage
    protected override void OnTriggerEnter2D(Collider2D other)
    {
        return;
    }

    protected override void OnTriggerExit2D(Collider2D other)
    {
        return;
    }

}
