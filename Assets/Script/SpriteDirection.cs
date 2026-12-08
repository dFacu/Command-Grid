using UnityEngine;

public class SpriteDirection : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SpriteRenderer spriteRenderer2;

    // true = mira a la derecha
    // false = mira a la izquierda
    [SerializeField] private bool miraDerechaPorDefecto = true;

    public void MirarDerecha()
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = !miraDerechaPorDefecto;

        if (spriteRenderer2 != null)
            spriteRenderer2.flipX = !miraDerechaPorDefecto;
    }

    public void MirarIzquierda()
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = miraDerechaPorDefecto;

        if (spriteRenderer2 != null)
            spriteRenderer2.flipX = miraDerechaPorDefecto;
    }
}
