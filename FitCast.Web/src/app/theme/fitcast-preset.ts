import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';

// Values come from the FitCast Design System tokens; see the vault note Documentation/UI Redesign.md.
export const FitCastPreset = definePreset(Aura, {
  primitive: {
    borderRadius: {
      none: '0',
      xs: '4px',
      sm: '6px',
      md: '8px',
      lg: '10px',
      xl: '12px'
    }
  },
  semantic: {
    primary: {
      50: '#e6effb',
      100: '#ccdef6',
      200: '#9dbeec',
      300: '#6b9bdf',
      400: '#3577ce',
      500: '#0058be',
      600: '#00449a',
      700: '#003a84',
      800: '#002f6b',
      900: '#002452',
      950: '#00173a'
    },
    focusRing: {
      width: '2px',
      style: 'solid',
      color: '{primary.color}',
      offset: '2px',
      shadow: 'none'
    },
    formField: {
      focusRing: {
        width: '3px',
        style: 'solid',
        color: '{primary.50}',
        offset: '0',
        shadow: 'none'
      }
    },
    content: {
      borderRadius: '{border.radius.lg}'
    },
    overlay: {
      select: {
        borderRadius: '{border.radius.lg}',
        shadow: '0 12px 32px rgba(15, 30, 61, 0.14)'
      },
      popover: {
        borderRadius: '{border.radius.lg}',
        shadow: '0 12px 32px rgba(15, 30, 61, 0.14)'
      },
      modal: {
        borderRadius: '{border.radius.xl}',
        shadow: '0 24px 64px rgba(15, 30, 61, 0.24)'
      },
      navigation: {
        shadow: '0 12px 32px rgba(15, 30, 61, 0.14)'
      }
    },
    colorScheme: {
      light: {
        surface: {
          0: '#ffffff',
          50: '#f6f8fb',
          100: '#eef2f7',
          200: '#e3e8ef',
          300: '#c5cdd8',
          400: '#8592a6',
          500: '#5b6676',
          600: '#465163',
          700: '#333d4f',
          800: '#1f2a40',
          900: '#0f1e3d',
          950: '#0a1429'
        },
        primary: {
          color: '{primary.500}',
          contrastColor: '#ffffff',
          hoverColor: '{primary.600}',
          activeColor: '{primary.700}'
        },
        highlight: {
          background: '{primary.50}',
          focusBackground: '{primary.100}',
          color: '{primary.700}',
          focusColor: '{primary.800}'
        },
        mask: {
          background: 'rgba(15, 30, 61, 0.42)'
        },
        text: {
          color: '{surface.900}',
          hoverColor: '{surface.950}',
          mutedColor: '{surface.500}',
          hoverMutedColor: '{surface.600}'
        },
        formField: {
          borderColor: '{surface.400}',
          hoverBorderColor: '{surface.500}',
          invalidBorderColor: '{status.danger.color}',
          color: '{text.color}',
          placeholderColor: '{text.muted.color}',
          invalidPlaceholderColor: '{status.danger.color}'
        },
        content: {
          borderColor: '{surface.200}'
        }
      }
    }
  },
  extend: {
    colorScheme: {
      light: {
        rowHover: {
          background: '#f8fbff'
        },
        nav: {
          background: '#0f1e3d',
          activeBackground: '#1d3566',
          borderColor: '#1c2c4f',
          color: '#b9c5d9',
          accentColor: '#7fb2f5'
        },
        status: {
          success: {
            color: '#12805c',
            background: '#e5f4ee'
          },
          warning: {
            color: '#9a4a00',
            background: '#fdf0e1'
          },
          danger: {
            color: '#b42318',
            background: '#fdecea'
          }
        },
        chart: {
          current: '{primary.color}',
          past: '#9db9e3'
        },
        sessionLength: {
          short: '#0058be',
          medium: '#12805c',
          long: '#6d3fc0'
        }
      }
    }
  },
  components: {
    button: {
      root: {
        label: {
          fontWeight: '600'
        }
      },
      colorScheme: {
        light: {
          root: {
            danger: {
              background: '{status.danger.color}',
              hoverBackground: '#8f1c13',
              activeBackground: '#7a1810',
              borderColor: '{status.danger.color}',
              hoverBorderColor: '#8f1c13',
              activeBorderColor: '#7a1810',
              focusRing: {
                color: '{status.danger.color}'
              }
            }
          },
          outlined: {
            secondary: {
              borderColor: '{form.field.border.color}',
              color: '{text.color}'
            },
            danger: {
              hoverBackground: '{status.danger.background}',
              borderColor: '{status.danger.color}',
              color: '{status.danger.color}'
            }
          },
          text: {
            danger: {
              hoverBackground: '{status.danger.background}',
              color: '{status.danger.color}'
            }
          }
        }
      }
    },
    menu: {
      list: {
        padding: '0.25rem',
        gap: '2px'
      },
      item: {
        padding: '0.5rem 0.75rem',
        borderRadius: '{border.radius.sm}',
        focusBackground: '{surface.50}',
        color: '{text.color}',
        icon: {
          color: '{text.muted.color}'
        }
      }
    },
    tag: {
      root: {
        fontSize: '0.75rem',
        fontWeight: '600',
        padding: '0.1875rem 0.625rem',
        roundedBorderRadius: '999px'
      },
      colorScheme: {
        light: {
          success: {
            background: '{status.success.background}',
            color: '{status.success.color}'
          },
          info: {
            background: '{primary.50}',
            color: '{primary.color}'
          },
          warn: {
            background: '{status.warning.background}',
            color: '{status.warning.color}'
          },
          danger: {
            background: '{status.danger.background}',
            color: '{status.danger.color}'
          },
          secondary: {
            background: '{surface.100}',
            color: '{text.muted.color}'
          }
        }
      }
    },
    drawer: {
      root: {
        shadow: '-16px 0 48px rgba(15, 30, 61, 0.18)'
      }
    },
    datatable: {
      headerCell: {
        background: '{surface.50}',
        color: '{text.muted.color}',
        selectedBackground: '{primary.50}',
        selectedColor: '{primary.700}'
      },
      columnTitle: {
        fontWeight: '600'
      },
      row: {
        hoverBackground: '{row.hover.background}'
      },
      bodyCell: {
        borderColor: '{surface.100}'
      }
    }
  }
});
